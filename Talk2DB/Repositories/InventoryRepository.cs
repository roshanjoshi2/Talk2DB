using Microsoft.EntityFrameworkCore;
using Talk2DB.Data;
using Talk2DB.Models;

namespace Talk2DB.Repositories
{
    public class InventoryRepository : IInventoryRepository
    {
        private readonly Talk2DbContext _db;

        public InventoryRepository(Talk2DbContext db)
        {
            _db = db;
        }

        public async Task<IReadOnlyList<Inventory>> ListInventoryAsync(
            string? search = null,
            int? take = null,
            CancellationToken cancellationToken = default)
        {
            IQueryable<Inventory> query = _db.Inventories.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = $"%{search.Trim()}%";
                query = query.Where(i =>
                    EF.Functions.Like(i.Name, term) || EF.Functions.Like(i.Description, term));
            }

            query = query.OrderBy(i => i.Name);
            if (take.HasValue) { query = query.Take(take.Value); }

            return await query.ToListAsync(cancellationToken);
        }

        public Task<Inventory?> GetInventoryByIdAsync(int inventoryId, CancellationToken cancellationToken = default)
        {
            return _db.Inventories
                .AsNoTracking()
                .FirstOrDefaultAsync(i => i.InventoryId == inventoryId, cancellationToken);
        }

        public Task<Inventory?> FindInventoryByNameAsync(string name, CancellationToken cancellationToken = default)
        {
            var trimmed = (name ?? string.Empty).Trim();

            // The column collation is case insensitive, so a plain equality match is enough
            // and stays translatable to SQL.
            return _db.Inventories
                .AsNoTracking()
                .FirstOrDefaultAsync(i => i.Name == trimmed, cancellationToken);
        }

        public async Task<Inventory> AddInventoryAsync(Inventory item, CancellationToken cancellationToken = default)
        {
            // InventoryId is an identity column, so let the database assign it.
            item.InventoryId = 0;

            var opening = item.QuantityOnHand;

            await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

            _db.Inventories.Add(item);
            await _db.SaveChangesAsync(cancellationToken);

            // Stock that exists at creation still has to appear in the ledger, or the log
            // stops explaining how the warehouse reached its current total.
            if (opening > 0)
            {
                _db.InventoryTransactions.Add(new InventoryTransaction
                {
                    InventoryId = item.InventoryId,
                    ProductId = null,
                    Store = string.Empty,
                    StoreId = 0,
                    Quantity = opening,
                    OccurredUtc = DateTime.UtcNow,
                    Note = "Opening stock"
                });

                await _db.SaveChangesAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
            return item;
        }

        public async Task<bool> UpdateInventoryAsync(Inventory item, CancellationToken cancellationToken = default)
        {
            // Load the tracked row and copy the scalars onto it, rather than attaching the
            // incoming detached instance — that keeps the update to the columns we own and
            // gives a clean "not found" answer instead of a concurrency exception.
            var existing = await _db.Inventories
                .FirstOrDefaultAsync(i => i.InventoryId == item.InventoryId, cancellationToken);

            if (existing is null)
            {
                return false;
            }

            // Stock is not editable here: it moves only through a send or a receipt, both of
            // which write the ledger. An edit that could rewrite the total would let units
            // appear without a movement explaining them.
            item.QuantityOnHand = existing.QuantityOnHand;

            _db.Entry(existing).CurrentValues.SetValues(item);
            await _db.SaveChangesAsync(cancellationToken);
            return true;
        }

        public async Task<OperationResult> DeleteInventoryAsync(int inventoryId, CancellationToken cancellationToken = default)
        {
            var existing = await _db.Inventories
                .FirstOrDefaultAsync(i => i.InventoryId == inventoryId, cancellationToken);

            if (existing is null)
            {
                return OperationResult.Failed($"No inventory item exists with id {inventoryId}.");
            }

            var stockedBy = await _db.Products
                .Where(p => p.InventoryId == inventoryId)
                .Select(p => p.Store)
                .ToListAsync(cancellationToken);

            if (stockedBy.Count > 0)
            {
                return OperationResult.Failed(
                    $"\"{existing.Name}\" is still stocked by {string.Join(", ", stockedBy.Distinct())}. "
                    + "Delete those product rows first.");
            }

            var logged = await _db.InventoryTransactions
                .CountAsync(t => t.InventoryId == inventoryId, cancellationToken);

            _db.Inventories.Remove(existing);
            await _db.SaveChangesAsync(cancellationToken);

            // The movement rows cascade with the master, so say how much history went with it.
            return OperationResult.Ok(logged == 0
                ? $"Deleted \"{existing.Name}\"."
                : $"Deleted \"{existing.Name}\" and its {logged} logged movement(s).");
        }

        public async Task<IReadOnlyList<InventoryTransaction>> ListTransactionsAsync(
            int? inventoryId = null,
            int? storeId = null,
            int? take = null,
            CancellationToken cancellationToken = default)
        {
            IQueryable<InventoryTransaction> query = _db.InventoryTransactions
                .AsNoTracking()
                .Include(t => t.Inventory);

            if (inventoryId.HasValue) { query = query.Where(t => t.InventoryId == inventoryId.Value); }
            if (storeId.HasValue) { query = query.Where(t => t.StoreId == storeId.Value); }

            query = query.OrderByDescending(t => t.OccurredUtc).ThenByDescending(t => t.TransactionId);
            if (take.HasValue) { query = query.Take(take.Value); }

            return await query.ToListAsync(cancellationToken);
        }

        public async Task<StockTransferResult> SendToStoreAsync(
            int inventoryId,
            string store,
            int storeId,
            int quantity,
            string note,
            CancellationToken cancellationToken = default)
        {
            if (quantity <= 0)
            {
                return StockTransferResult.Failed("Send at least one unit.");
            }

            var master = await _db.Inventories
                .AsNoTracking()
                .FirstOrDefaultAsync(i => i.InventoryId == inventoryId, cancellationToken);

            if (master is null)
            {
                return StockTransferResult.Failed($"No inventory item exists with id {inventoryId}.");
            }

            await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

            // The stock check and the decrement are one conditional UPDATE, so two sends racing
            // for the last units cannot both pass a separate read-then-write check.
            var claimed = await _db.Inventories
                .Where(i => i.InventoryId == inventoryId && i.QuantityOnHand >= quantity)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(i => i.QuantityOnHand, i => i.QuantityOnHand - quantity),
                    cancellationToken);

            if (claimed == 0)
            {
                await transaction.RollbackAsync(cancellationToken);

                var onHand = await _db.Inventories
                    .Where(i => i.InventoryId == inventoryId)
                    .Select(i => i.QuantityOnHand)
                    .FirstOrDefaultAsync(cancellationToken);

                return StockTransferResult.Failed(
                    $"Not enough stock to send: {master.Name} has {onHand} on hand and {quantity} "
                    + $"{(quantity == 1 ? "unit was" : "units were")} requested for {store}.");
            }

            var product = await _db.Products
                .FirstOrDefaultAsync(p => p.InventoryId == inventoryId && p.StoreId == storeId, cancellationToken);

            if (product is null)
            {
                // The store does not stock this item yet, so open a shelf row from the master.
                product = NewStoreRow(master, store, storeId, quantity);
                _db.Products.Add(product);
            }
            else
            {
                product.Inventory += quantity;
            }

            // Saved before the log row so a newly created product has its identity assigned.
            await _db.SaveChangesAsync(cancellationToken);

            var movement = new InventoryTransaction
            {
                InventoryId = inventoryId,
                ProductId = product.ProductId,
                Store = product.Store,
                StoreId = storeId,
                Quantity = -quantity,
                OccurredUtc = DateTime.UtcNow,
                Note = note ?? string.Empty
            };

            _db.InventoryTransactions.Add(movement);
            await _db.SaveChangesAsync(cancellationToken);

            // Read back inside the transaction rather than assuming the value we started from,
            // which another send may have moved between the load and the decrement.
            var remaining = await _db.Inventories
                .Where(i => i.InventoryId == inventoryId)
                .Select(i => i.QuantityOnHand)
                .FirstAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return new StockTransferResult(
                true,
                $"Sent {quantity} × {master.Name} to {product.Store}.",
                movement.TransactionId,
                remaining,
                product.ProductId,
                product.Inventory);
        }

        public async Task<StockTransferResult> ReceiveIntoWarehouseAsync(
            int inventoryId,
            int quantity,
            string note,
            CancellationToken cancellationToken = default)
        {
            if (quantity <= 0)
            {
                return StockTransferResult.Failed("Receive at least one unit.");
            }

            var master = await _db.Inventories
                .FirstOrDefaultAsync(i => i.InventoryId == inventoryId, cancellationToken);

            if (master is null)
            {
                return StockTransferResult.Failed($"No inventory item exists with id {inventoryId}.");
            }

            await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

            master.QuantityOnHand += quantity;

            _db.InventoryTransactions.Add(new InventoryTransaction
            {
                InventoryId = inventoryId,
                ProductId = null,
                Store = string.Empty,
                StoreId = 0,
                Quantity = quantity,
                OccurredUtc = DateTime.UtcNow,
                Note = note ?? string.Empty
            });

            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new StockTransferResult(
                true,
                $"Received {quantity} × {master.Name} into the warehouse.",
                RemainingOnHand: master.QuantityOnHand);
        }

        // A store's first shelf row copies the master's catalogue columns; only the on-hand
        // count and the store are specific to the placement.
        private static Product NewStoreRow(Inventory master, string store, int storeId, int quantity) => new()
        {
            InventoryId = master.InventoryId,
            Name = master.Name,
            Description = master.Description,
            Department = master.Department,
            DepartmentId = master.DepartmentId,
            UPC = master.UPC,
            Size = master.Size,
            Sell1For = master.Sell1For,
            Promotion = master.Promotion,
            PromotionDescription = master.PromotionDescription,
            Store = store,
            StoreId = storeId,
            Inventory = quantity
        };
    }
}

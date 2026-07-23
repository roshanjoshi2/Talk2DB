using Talk2DB.Models;
using Talk2DB.Repositories;

namespace Talk2DB.Services
{
    public class InventoryService : IInventoryService
    {
        // Guard rails so an unfiltered listing cannot pull the whole table into the view.
        private const int MaxListRows = 500;
        private const int MaxLogRows = 50;

        private readonly IInventoryRepository _inventory;
        private readonly IProductRepository _products;

        public InventoryService(IInventoryRepository inventory, IProductRepository products)
        {
            _inventory = inventory;
            _products = products;
        }

        public Task<IReadOnlyList<Inventory>> ListInventoryAsync(
            string? search = null,
            CancellationToken cancellationToken = default)
        {
            return _inventory.ListInventoryAsync(search, MaxListRows, cancellationToken);
        }

        public Task<Inventory?> GetInventoryAsync(int inventoryId, CancellationToken cancellationToken = default)
        {
            return _inventory.GetInventoryByIdAsync(inventoryId, cancellationToken);
        }

        public Task<Inventory?> FindInventoryByNameAsync(string name, CancellationToken cancellationToken = default)
        {
            return string.IsNullOrWhiteSpace(name)
                ? Task.FromResult<Inventory?>(null)
                : _inventory.FindInventoryByNameAsync(name, cancellationToken);
        }

        public async Task<Inventory> CreateInventoryAsync(Inventory item, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(item);

            Normalize(item);
            if (item.Name.Length == 0)
            {
                throw new ArgumentException("Give the inventory item a name.");
            }

            // Names are how the chat layer addresses items, so a duplicate would make one of
            // the two unreachable by name.
            var clash = await _inventory.FindInventoryByNameAsync(item.Name, cancellationToken);
            if (clash is not null)
            {
                throw new ArgumentException($"An inventory item named \"{item.Name}\" already exists.");
            }

            if (item.QuantityOnHand < 0)
            {
                throw new ArgumentException("Opening stock cannot be negative.");
            }

            return await _inventory.AddInventoryAsync(item, cancellationToken);
        }

        public async Task<bool> UpdateInventoryAsync(Inventory item, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(item);

            Normalize(item);
            if (item.Name.Length == 0)
            {
                throw new ArgumentException("Give the inventory item a name.");
            }

            var clash = await _inventory.FindInventoryByNameAsync(item.Name, cancellationToken);
            if (clash is not null && clash.InventoryId != item.InventoryId)
            {
                throw new ArgumentException($"An inventory item named \"{item.Name}\" already exists.");
            }

            return await _inventory.UpdateInventoryAsync(item, cancellationToken);
        }

        public Task<OperationResult> DeleteInventoryAsync(int inventoryId, CancellationToken cancellationToken = default)
        {
            return _inventory.DeleteInventoryAsync(inventoryId, cancellationToken);
        }

        // Model binding can leave an optional text box null, and the columns are NOT NULL.
        private static void Normalize(Inventory item)
        {
            item.Name = (item.Name ?? string.Empty).Trim();
            item.Description = (item.Description ?? string.Empty).Trim();
            item.Department = (item.Department ?? string.Empty).Trim();
            item.Promotion = (item.Promotion ?? string.Empty).Trim();
            item.PromotionDescription = (item.PromotionDescription ?? string.Empty).Trim();
        }

        public Task<IReadOnlyList<InventoryTransaction>> ListTransactionsAsync(
            int? inventoryId = null,
            int? storeId = null,
            CancellationToken cancellationToken = default)
        {
            return _inventory.ListTransactionsAsync(inventoryId, storeId, MaxLogRows, cancellationToken);
        }

        public async Task<StockTransferResult> SendToStoreAsync(
            SendToStoreInput request,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            var store = (request.Store ?? string.Empty).Trim();
            if (store.Length == 0)
            {
                return StockTransferResult.Failed("Name the store the stock is going to.");
            }

            var storeId = request.StoreId;
            if (storeId <= 0)
            {
                // Reuse the id an existing row already carries for that store name so the
                // lookups stay consistent, and only mint a new id when the name is new.
                var stores = await _products.ListStoresAsync(cancellationToken);
                var match = stores.FirstOrDefault(
                    s => string.Equals(s.Name, store, StringComparison.OrdinalIgnoreCase));

                if (match is not null)
                {
                    store = match.Name;
                    storeId = match.Id;
                }
                else
                {
                    storeId = stores.Count == 0 ? 1 : stores.Max(s => s.Id) + 1;
                }
            }

            return await _inventory.SendToStoreAsync(
                request.InventoryId,
                store,
                storeId,
                request.Quantity,
                (request.Note ?? string.Empty).Trim(),
                cancellationToken);
        }

        public Task<StockTransferResult> ReceiveIntoWarehouseAsync(
            int inventoryId,
            int quantity,
            string note,
            CancellationToken cancellationToken = default)
        {
            return _inventory.ReceiveIntoWarehouseAsync(
                inventoryId, quantity, (note ?? string.Empty).Trim(), cancellationToken);
        }

        public async Task<InventoryListViewModel> BuildInventoryListAsync(
            string? search = null,
            CancellationToken cancellationToken = default)
        {
            // Sequential: a DbContext instance cannot serve overlapping queries.
            var items = await _inventory.ListInventoryAsync(search, MaxListRows, cancellationToken);
            var log = await _inventory.ListTransactionsAsync(take: MaxLogRows, cancellationToken: cancellationToken);
            var stores = await _products.ListStoresAsync(cancellationToken);

            return new InventoryListViewModel
            {
                Items = items,
                RecentTransactions = log,
                Stores = stores,
                Search = search
            };
        }
    }
}

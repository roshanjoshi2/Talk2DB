using Microsoft.EntityFrameworkCore;
using Talk2DB.Data;
using Talk2DB.Models;

namespace Talk2DB.Repositories
{
    public class ProductRepository : IProductRepository
    {
        private readonly Talk2DbContext _db;

        public ProductRepository(Talk2DbContext db)
        {
            _db = db;
        }

        public async Task<IReadOnlyList<Product>> ListAllProductsAsync(
            ProductFilter? filter = null,
            int? skip = null,
            int? take = null,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter(_db.Products.AsNoTracking(), filter)
                .OrderBy(p => p.Name)
                .ThenBy(p => p.ProductId);

            IQueryable<Product> paged = query;
            if (skip.HasValue) { paged = paged.Skip(skip.Value); }
            if (take.HasValue) { paged = paged.Take(take.Value); }

            return await paged.ToListAsync(cancellationToken);
        }

        public Task<int> CountProductsAsync(
            ProductFilter? filter = null,
            CancellationToken cancellationToken = default)
        {
            return ApplyFilter(_db.Products.AsNoTracking(), filter).CountAsync(cancellationToken);
        }

        public Task<Product?> GetProductByIdAsync(int productId, CancellationToken cancellationToken = default)
        {
            return _db.Products
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.ProductId == productId, cancellationToken);
        }

        public Task<bool> ProductExistsAsync(int productId, CancellationToken cancellationToken = default)
        {
            return _db.Products.AnyAsync(p => p.ProductId == productId, cancellationToken);
        }

        public async Task<Product> AddProductAsync(Product product, CancellationToken cancellationToken = default)
        {
            // ProductId is an identity column, so let the database assign it.
            product.ProductId = 0;

            _db.Products.Add(product);
            await _db.SaveChangesAsync(cancellationToken);
            return product;
        }

        public async Task<bool> UpdateProductAsync(Product product, CancellationToken cancellationToken = default)
        {
            // Load the tracked row and copy the scalars onto it, rather than attaching the
            // incoming detached instance — that keeps the update to the columns we own and
            // gives a clean "not found" answer instead of a concurrency exception.
            var existing = await _db.Products
                .FirstOrDefaultAsync(p => p.ProductId == product.ProductId, cancellationToken);

            if (existing is null)
            {
                return false;
            }

            // Stock and the master row it came from are not editable through a product update:
            // units only move via IInventoryRepository.SendToStoreAsync, which logs the movement
            // and decrements the warehouse. Letting an edit overwrite them would let a caller
            // conjure stock that never left inventory.
            product.Inventory = existing.Inventory;
            product.InventoryId = existing.InventoryId;

            _db.Entry(existing).CurrentValues.SetValues(product);
            await _db.SaveChangesAsync(cancellationToken);
            return true;
        }

        public async Task<bool> DeleteProductAsync(int productId, CancellationToken cancellationToken = default)
        {
            var existing = await _db.Products
                .FirstOrDefaultAsync(p => p.ProductId == productId, cancellationToken);

            if (existing is null)
            {
                return false;
            }

            _db.Products.Remove(existing);
            await _db.SaveChangesAsync(cancellationToken);
            return true;
        }

        // The DISTINCT runs in SQL over an anonymous type; EF cannot translate Distinct()
        // over a projection into a named type, so LookupItem is built after materializing.
        public async Task<IReadOnlyList<LookupItem>> ListStoresAsync(CancellationToken cancellationToken = default)
        {
            var rows = await _db.Products
                .AsNoTracking()
                .Select(p => new { p.StoreId, p.Store })
                .Distinct()
                .OrderBy(s => s.Store)
                .ToListAsync(cancellationToken);

            return rows.Select(r => new LookupItem(r.StoreId, r.Store)).ToList();
        }

        // Each clause is skipped when its filter value is absent, so the composed SQL only
        // contains the predicates the caller actually asked for.
        private static IQueryable<Product> ApplyFilter(IQueryable<Product> query, ProductFilter? filter)
        {
            if (filter is null)
            {
                return query;
            }

            if (filter.InventoryId.HasValue)
            {
                query = query.Where(p => p.InventoryId == filter.InventoryId.Value);
            }

            if (filter.StoreId.HasValue)
            {
                query = query.Where(p => p.StoreId == filter.StoreId.Value);
            }
            else if (!string.IsNullOrWhiteSpace(filter.Store))
            {
                var store = filter.Store.Trim();
                query = query.Where(p => p.Store == store);
            }

            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var term = $"%{filter.Search.Trim()}%";
                query = query.Where(p =>
                    EF.Functions.Like(p.Name, term) || EF.Functions.Like(p.Description, term));
            }

            return query;
        }
    }
}

using Talk2DB.Models;
using Talk2DB.Repositories;

namespace Talk2DB.Services
{
    public class ProductService : IProductService
    {
        // Guard rail so an unfiltered listing cannot pull the whole table into the view.
        private const int MaxListRows = 500;

        private readonly IProductRepository _products;
        private readonly IInventoryRepository _inventory;

        public ProductService(IProductRepository products, IInventoryRepository inventory)
        {
            _products = products;
            _inventory = inventory;
        }

        public Task<IReadOnlyList<Product>> ListAllProductsAsync(
            ProductFilter? filter = null,
            CancellationToken cancellationToken = default)
        {
            return _products.ListAllProductsAsync(filter, cancellationToken: cancellationToken);
        }

        public Task<IReadOnlyList<Product>> ListProductsByInventoryAsync(
            int inventoryId,
            CancellationToken cancellationToken = default)
        {
            var filter = new ProductFilter { InventoryId = inventoryId };
            return _products.ListAllProductsAsync(filter, cancellationToken: cancellationToken);
        }

        public Task<IReadOnlyList<Product>> ListProductsByStoreAsync(
            int storeId,
            CancellationToken cancellationToken = default)
        {
            var filter = new ProductFilter { StoreId = storeId };
            return _products.ListAllProductsAsync(filter, cancellationToken: cancellationToken);
        }

        public Task<Product?> GetProductAsync(int productId, CancellationToken cancellationToken = default)
        {
            return _products.GetProductByIdAsync(productId, cancellationToken);
        }

        public async Task<Product> CreateProductAsync(Product product, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(product);

            var master = await _inventory.GetInventoryByIdAsync(product.InventoryId, cancellationToken);
            if (master is null)
            {
                throw new ArgumentException(
                    product.InventoryId == 0
                        ? "Choose the inventory item this product is stocked from."
                        : $"No inventory item exists with id {product.InventoryId}.");
            }

            // A new shelf row starts empty: stock reaches a store only by being sent from
            // inventory, which is what keeps the two tables reconciled.
            product.Inventory = 0;

            Normalize(product);
            return await _products.AddProductAsync(product, cancellationToken);
        }

        public Task<bool> UpdateProductAsync(Product product, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(product);

            Normalize(product);
            return _products.UpdateProductAsync(product, cancellationToken);
        }

        public Task<bool> DeleteProductAsync(int productId, CancellationToken cancellationToken = default)
        {
            return _products.DeleteProductAsync(productId, cancellationToken);
        }

        // Trims the text the user typed so filtering on an exact store name is not defeated
        // by stray whitespace.
        private static void Normalize(Product product)
        {
            product.Name = Clean(product.Name);
            product.Description = Clean(product.Description);
            product.Department = Clean(product.Department);
            product.Store = Clean(product.Store);
            product.Promotion = Clean(product.Promotion);
            product.PromotionDescription = Clean(product.PromotionDescription);
        }

        // Model binding can leave an optional text box null, and the columns are NOT NULL.
        private static string Clean(string? value) => value?.Trim() ?? string.Empty;

        public async Task<ProductListViewModel> BuildProductListAsync(
            ProductFilter? filter = null,
            CancellationToken cancellationToken = default)
        {
            filter ??= new ProductFilter();

            // Sequential: a DbContext instance cannot serve overlapping queries.
            var items = await _products.ListAllProductsAsync(
                filter, take: MaxListRows, cancellationToken: cancellationToken);
            var total = await _products.CountProductsAsync(filter, cancellationToken);
            var stores = await _products.ListStoresAsync(cancellationToken);

            return new ProductListViewModel
            {
                Products = items,
                TotalCount = total,
                Filter = filter,
                Stores = stores
            };
        }
    }
}

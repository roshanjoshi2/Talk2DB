using Talk2DB.Models;

namespace Talk2DB.Services
{
    public interface IProductService
    {
        Task<IReadOnlyList<Product>> ListAllProductsAsync(
            ProductFilter? filter = null,
            CancellationToken cancellationToken = default);

        // The per-store rows stocked from one inventory master row.
        Task<IReadOnlyList<Product>> ListProductsByInventoryAsync(
            int inventoryId,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<Product>> ListProductsByStoreAsync(
            int storeId,
            CancellationToken cancellationToken = default);

        Task<Product?> GetProductAsync(int productId, CancellationToken cancellationToken = default);

        // Inserts the product and returns it with the database generated ProductId.
        Task<Product> CreateProductAsync(Product product, CancellationToken cancellationToken = default);

        // Returns false when no product with that id exists.
        Task<bool> UpdateProductAsync(Product product, CancellationToken cancellationToken = default);

        // Returns false when no product with that id exists.
        Task<bool> DeleteProductAsync(int productId, CancellationToken cancellationToken = default);

        // Everything the product list screen needs: rows, total count and filter drop-downs.
        Task<ProductListViewModel> BuildProductListAsync(
            ProductFilter? filter = null,
            CancellationToken cancellationToken = default);
    }
}

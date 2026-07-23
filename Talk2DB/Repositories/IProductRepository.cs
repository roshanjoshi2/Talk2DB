using Talk2DB.Models;

namespace Talk2DB.Repositories
{
    public interface IProductRepository
    {
        // Returns every product matching the filter. Pass null (or an empty filter) for all products.
        Task<IReadOnlyList<Product>> ListAllProductsAsync(
            ProductFilter? filter = null,
            int? skip = null,
            int? take = null,
            CancellationToken cancellationToken = default);

        Task<int> CountProductsAsync(
            ProductFilter? filter = null,
            CancellationToken cancellationToken = default);

        Task<Product?> GetProductByIdAsync(int productId, CancellationToken cancellationToken = default);

        Task<bool> ProductExistsAsync(int productId, CancellationToken cancellationToken = default);

        // Inserts the product and returns it with the database generated ProductId.
        Task<Product> AddProductAsync(Product product, CancellationToken cancellationToken = default);

        // Returns false when no product with that id exists.
        Task<bool> UpdateProductAsync(Product product, CancellationToken cancellationToken = default);

        // Returns false when no product with that id exists.
        Task<bool> DeleteProductAsync(int productId, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<LookupItem>> ListStoresAsync(CancellationToken cancellationToken = default);
    }
}

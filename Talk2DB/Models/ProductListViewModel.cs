namespace Talk2DB.Models
{
    public class ProductListViewModel
    {
        public IReadOnlyList<Product> Products { get; set; } = Array.Empty<Product>();
        public ProductFilter Filter { get; set; } = new ProductFilter();

        public IReadOnlyList<LookupItem> Stores { get; set; } = Array.Empty<LookupItem>();

        // Total rows matching the filter, before paging.
        public int TotalCount { get; set; }
    }
}

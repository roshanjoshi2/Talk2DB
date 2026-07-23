namespace Talk2DB.Models
{
    // Optional filters for a product listing. A null/empty property means "do not filter on this".
    // Both the id and the name variants are accepted so a caller that only knows the display
    // name (for example the chat layer) does not have to resolve the id first.
    public class ProductFilter
    {
        public int? StoreId { get; set; }
        public string? Store { get; set; }

        // Narrows to the store rows stocked from one inventory master row.
        public int? InventoryId { get; set; }

        // Free text matched against the product name and description.
        public string? Search { get; set; }

        public bool HasAny =>
            StoreId.HasValue
            || InventoryId.HasValue
            || !string.IsNullOrWhiteSpace(Store)
            || !string.IsNullOrWhiteSpace(Search);
    }
}

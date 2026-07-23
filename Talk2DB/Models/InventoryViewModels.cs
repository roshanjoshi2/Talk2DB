using System.ComponentModel.DataAnnotations;

namespace Talk2DB.Models
{
    // What the inventory screen shows: master stock rows plus the recent movement log.
    public class InventoryListViewModel
    {
        public IReadOnlyList<Inventory> Items { get; set; } = Array.Empty<Inventory>();
        public IReadOnlyList<InventoryTransaction> RecentTransactions { get; set; } = Array.Empty<InventoryTransaction>();
        public IReadOnlyList<LookupItem> Stores { get; set; } = Array.Empty<LookupItem>();

        public string? Search { get; set; }
    }

    // A request to send stock from the warehouse to a store.
    public class SendToStoreInput
    {
        [Display(Name = "Inventory item")]
        public int InventoryId { get; set; }

        [Required]
        [StringLength(100)]
        public string Store { get; set; } = string.Empty;

        // Optional: resolved from the store name when it is left at zero.
        public int StoreId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Send at least one unit.")]
        public int Quantity { get; set; }

        [StringLength(500)]
        public string Note { get; set; } = string.Empty;
    }

    // Outcome of an operation that can be legitimately refused (a delete that would strand
    // store rows, say), reported rather than thrown so callers can show the reason.
    public record OperationResult(bool Success, string Message)
    {
        public static OperationResult Ok(string message) => new(true, message);
        public static OperationResult Failed(string message) => new(false, message);
    }

    // Outcome of a stock movement. A refused send (not enough on hand, unknown item) comes
    // back as Success = false with a message the UI and the chat tools can both surface,
    // rather than as an exception.
    public record StockTransferResult(
        bool Success,
        string Message,
        int? TransactionId = null,
        int? RemainingOnHand = null,
        int? ProductId = null,
        int? StoreOnHand = null)
    {
        public static StockTransferResult Failed(string message) => new(false, message);
    }
}

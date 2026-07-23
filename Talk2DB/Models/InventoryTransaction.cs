using System.ComponentModel.DataAnnotations;

namespace Talk2DB.Models
{
    // One logged stock movement against an inventory master row. A send to a store carries a
    // negative Quantity (stock leaving the warehouse); a receipt into the warehouse carries a
    // positive one. Rows are append only — the log is the history of where stock went.
    public class InventoryTransaction
    {
        public int TransactionId { get; set; }

        public int InventoryId { get; set; }
        public Inventory? Inventory { get; set; }

        // The store row that received the stock. Null for a warehouse receipt, and cleared
        // if that product row is later deleted — the movement itself still happened.
        public int? ProductId { get; set; }
        public Product? Product { get; set; }

        [StringLength(100)]
        public string Store { get; set; } = string.Empty;
        public int StoreId { get; set; }

        // Units moved: negative out of the warehouse, positive into it.
        public int Quantity { get; set; }

        [Display(Name = "Occurred")]
        public DateTime OccurredUtc { get; set; }

        [StringLength(500)]
        public string Note { get; set; } = string.Empty;
    }
}

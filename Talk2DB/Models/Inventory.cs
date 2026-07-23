

using System.ComponentModel.DataAnnotations;

namespace Talk2DB.Models
{
    // The master stock record for an item, mirroring the product columns and adding the
    // quantity held centrally. Stock leaves this table when it is sent to a store: the
    // warehouse quantity drops, the receiving Product row goes up, and the movement is
    // written to InventoryTransaction.
    public class Inventory
    {
        public int InventoryId { get; set; }

        [Required]
        [StringLength(200)]
        public string Name { get; set; } = string.Empty;

        [StringLength(1000)]
        public string Description { get; set; } = string.Empty;

        [StringLength(100)]
        public string Department { get; set; } = string.Empty;
        public int DepartmentId { get; set; }

        [Range(0, int.MaxValue)]
        public int UPC { get; set; }

        [Range(0, int.MaxValue)]
        [Display(Name = "Quantity on hand")]
        public int QuantityOnHand { get; set; }

        [Range(0, 1_000_000)]
        public decimal Size { get; set; }

        [Range(0, 1_000_000)]
        [Display(Name = "Price")]
        [DataType(DataType.Currency)]
        public decimal Sell1For { get; set; }

        [StringLength(100)]
        public string Promotion { get; set; } = string.Empty;

        [StringLength(500)]
        [Display(Name = "Promotion detail")]
        public string PromotionDescription { get; set; } = string.Empty;

        // The per-store rows stocked from this master record.
        public List<Product> Products { get; set; } = [];

        public List<InventoryTransaction> Transactions { get; set; } = [];
    }
}

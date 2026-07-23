using System.ComponentModel.DataAnnotations;

namespace Talk2DB.Models
{
    public class Product
    {
        [Required]
        [StringLength(200)]
        public string Name { get; set; } = string.Empty;

        [StringLength(1000)]
        public string Description { get; set; } = string.Empty;

        [StringLength(100)]
        public string Department { get; set; } = string.Empty;
        public int DepartmentId { get; set; }
        public int ProductId { get; set; }

        [Range(0, int.MaxValue)]
        public int UPC { get; set; }

        // Units sitting at this store. Stock only arrives here by being sent from the
        // inventory master, which is what enforces that we never ship what we do not have.
        [Range(0, int.MaxValue)]
        [Display(Name = "On hand")]
        public int Inventory { get; set; }

        // The master stock row this product is stocked from.
        public int InventoryId { get; set; }
        public Inventory? InventoryItem { get; set; }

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

        [Required]
        [StringLength(100)]
        public string Store { get; set; } = string.Empty;
        public int StoreId { get; set; }
    }
}

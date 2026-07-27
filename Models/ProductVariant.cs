using System.ComponentModel.DataAnnotations;

namespace IMS.Models
{
    // A sellable/purchasable variant of a product (e.g. Lipstick - 5ml / Red)
    public class ProductVariant : BaseEntity
    {
        [Key]
        public int ProductVariantId { get; set; }

        [Required]
        public int ProductId { get; set; }
        public virtual Product Product { get; set; } = null!;

        [Required]
        [StringLength(50)]
        public string Sku { get; set; } = string.Empty; // Unique variant identifier

        [StringLength(200)]
        public string VariantName { get; set; } = string.Empty; // Auto-composed from attribute values

        // Barcode/QR for the variant
        public string? Barcode { get; set; }
        public string? BarcodeImagePath { get; set; }
        public string? QRCodeImagePath { get; set; }

        // Pricing per piece
        public decimal PurchasePrice { get; set; }
        public decimal SellingPrice { get; set; }

        // Low-stock threshold in pieces
        public int ReorderLevel { get; set; } = 0;

        public bool IsActive { get; set; } = true;

        // Navigation properties
        public virtual ICollection<VariantAttributeValue> AttributeValues { get; set; } = new List<VariantAttributeValue>();
        public virtual ICollection<Batch> Batches { get; set; } = new List<Batch>();
        public virtual ICollection<Inventory> Inventories { get; set; } = new List<Inventory>();
    }

    // Join: which attribute values define a variant (e.g. Size=5ml, Shade=Red)
    public class VariantAttributeValue : BaseEntity
    {
        [Key]
        public int VariantAttributeValueId { get; set; }

        [Required]
        public int ProductVariantId { get; set; }
        public virtual ProductVariant ProductVariant { get; set; } = null!;

        [Required]
        public int ProductAttributeValueId { get; set; }
        public virtual ProductAttributeValue AttributeValue { get; set; } = null!;
    }
}

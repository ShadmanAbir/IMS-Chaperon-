using System.ComponentModel.DataAnnotations;

namespace IMS.Models
{
    public class Product : BaseEntity
    {
        [Key]
        public int ProductId { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [StringLength(500)]
        public string Description { get; set; } = string.Empty;

        [StringLength(50)]
        public string ProductCode { get; set; } = string.Empty; // Unique product identifier

        public decimal PurchasePrice { get; set; }
        public decimal MarketPrice { get; set; }
        public decimal SafetyStock { get; set; }

        // Barcode/QR code for the product
        public string? Barcode { get; set; }

        // Product image
        public string? ImagePath { get; set; }

        // Generated barcode image path
        public string? BarcodeImagePath { get; set; }

        // Generated QR code image path
        public string? QRCodeImagePath { get; set; }

        public bool IsActive { get; set; } = true;

        // Navigation properties
        public int VendorId { get; set; }
        public virtual Vendor Vendor { get; set; } = null!;

        public virtual ICollection<PurchaseTransaction> Purchases { get; set; } = new List<PurchaseTransaction>();
        public virtual ICollection<SaleTransaction> Sales { get; set; } = new List<SaleTransaction>();
        public virtual ICollection<ProductUnit> ProductUnits { get; set; } = new List<ProductUnit>();
    }
}
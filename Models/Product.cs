using System.ComponentModel.DataAnnotations;

namespace IMS.Models
{
    // Parent product; all stock/pricing lives on its variants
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

        [StringLength(100)]
        public string? Brand { get; set; }

        [StringLength(100)]
        public string? Category { get; set; }

        // Product image
        public string? ImagePath { get; set; }

        public bool IsActive { get; set; } = true;

        // Navigation properties
        public int VendorId { get; set; }
        public virtual Vendor Vendor { get; set; } = null!;

        public virtual ICollection<ProductVariant> Variants { get; set; } = new List<ProductVariant>();
        public virtual ICollection<PackConversion> PackConversions { get; set; } = new List<PackConversion>();
    }
}

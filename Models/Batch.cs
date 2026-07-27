using System.ComponentModel.DataAnnotations;

namespace IMS.Models
{
    // A purchased/produced lot of a variant, tracked for expiry (FEFO)
    public class Batch : BaseEntity
    {
        [Key]
        public int BatchId { get; set; }

        [Required]
        public int ProductVariantId { get; set; }
        public virtual ProductVariant ProductVariant { get; set; } = null!;

        [Required]
        [StringLength(100)]
        public string BatchNumber { get; set; } = string.Empty;

        public DateTime? ManufactureDate { get; set; }
        public DateTime? ExpiryDate { get; set; }

        public bool IsActive { get; set; } = true;

        // Navigation properties
        public virtual ICollection<Inventory> Inventories { get; set; } = new List<Inventory>();

        // Convenience helpers
        public bool IsExpired => ExpiryDate.HasValue && ExpiryDate.Value.Date < DateTime.Today;
        public int? DaysToExpiry => ExpiryDate.HasValue ? (int)(ExpiryDate.Value.Date - DateTime.Today).TotalDays : null;
    }
}

using System.ComponentModel.DataAnnotations;

namespace IMS.Models
{
    public class ProductUnit : BaseEntity
    {
        [Key]
        public int ProductUnitId { get; set; }

        [Required]
        public int ProductId { get; set; }

        [Required]
        public int UnitConversionId { get; set; }

        // Unit usage context for this product
        public UnitUsageContext UsageContext { get; set; }

        // Whether this is the default unit for this context
        public bool IsDefault { get; set; } = false;

        // Conversion factor specific to this product (if different from standard)
        public decimal? CustomConversionFactor { get; set; }

        // Priority order for display in dropdowns
        public int DisplayOrder { get; set; } = 0;

        public bool IsActive { get; set; } = true;

        // Navigation properties
        public virtual Product Product { get; set; } = null!;
        public virtual UnitConversion UnitConversion { get; set; } = null!;
    }

    public enum UnitUsageContext
    {
        Purchase,    // Units available for purchasing
        Sale,        // Units available for selling
        Storage,     // Units for inventory/storage
        Production   // Units for production/manufacturing
    }
}
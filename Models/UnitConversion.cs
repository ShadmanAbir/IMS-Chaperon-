using System.ComponentModel.DataAnnotations;

namespace IMS.Models
{
    public class UnitConversion : BaseEntity
    {
        [Key]
        public int UnitConversionId { get; set; }

        [Required]
        [StringLength(50)]
        public string UnitName { get; set; } = string.Empty;

        [Required]
        [StringLength(10)]
        public string UnitSymbol { get; set; } = string.Empty;

        // Conversion factor to base unit (KG)
        public decimal ConversionToKg { get; set; } = 1;

        // Unit usage contexts
        public bool CanBuy { get; set; } = true;
        public bool CanSell { get; set; } = true;
        public bool CanStore { get; set; } = true;
        public bool CanProduce { get; set; } = true;

        // Unit category/type
        public UnitTypeEnum UnitType { get; set; } = UnitTypeEnum.Weight;

        [StringLength(200)]
        public string? Description { get; set; }

        public bool IsActive { get; set; } = true;

        // Navigation properties
        public virtual ICollection<ProductUnit> ProductUnits { get; set; } = new List<ProductUnit>();
    }

    public enum UnitTypeEnum
    {
        Weight,      // KG, Ton, Sack25, Sack50
        Volume,      // Liter, Milliliter
        Count,       // Pieces, Boxes
        Length,      // Meter, Centimeter
        Area,        // Square Meter
        Time         // Hour, Day
    }
}
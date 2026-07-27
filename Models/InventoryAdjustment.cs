using System.ComponentModel.DataAnnotations;

namespace IMS.Models
{
    public enum AdjustmentType
    {
        Damaged,
        Expired,
        StockCorrection
    }

    public enum AdjustmentReason
    {
        DamagedItem,
        QualityIssue,
        Expired,
        CountingError,
        DataEntryError,
        Other
    }

    public class InventoryAdjustment : BaseEntity
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int ProductVariantId { get; set; }
        public ProductVariant? ProductVariant { get; set; }

        [Required]
        public int BatchId { get; set; }
        public Batch? Batch { get; set; }

        [Required]
        public int WarehouseId { get; set; }
        public Warehouse? Warehouse { get; set; }

        [Required]
        public AdjustmentType Type { get; set; }

        [Required]
        public AdjustmentReason Reason { get; set; }

        [StringLength(500)]
        public string? Description { get; set; }

        // Quantity before adjustment (pieces)
        public int OriginalQuantity { get; set; }

        // Change applied (negative for reduction, positive for addition)
        public int QuantityChange { get; set; }

        [Required]
        [StringLength(100)]
        public string AdjustedBy { get; set; } = string.Empty;

        public DateTime AdjustmentDate { get; set; } = DateTime.Now;
    }
}

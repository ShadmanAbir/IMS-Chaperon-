using System.ComponentModel.DataAnnotations;

namespace IMS.Models
{
    // Rule linking two variants of the same product, e.g. 2 x 5ml = 1 x 10ml.
    // Repack can be executed in either direction from a single rule.
    public class PackConversion : BaseEntity
    {
        [Key]
        public int PackConversionId { get; set; }

        [Required]
        public int ProductId { get; set; }
        public virtual Product Product { get; set; } = null!;

        [Required]
        public int FromVariantId { get; set; }
        public virtual ProductVariant FromVariant { get; set; } = null!;

        [Required]
        [Range(1, int.MaxValue)]
        public int FromQuantity { get; set; } = 1;

        [Required]
        public int ToVariantId { get; set; }
        public virtual ProductVariant ToVariant { get; set; } = null!;

        [Required]
        [Range(1, int.MaxValue)]
        public int ToQuantity { get; set; } = 1;

        public bool IsActive { get; set; } = true;
    }

    // Audit record of a single executed repack
    public class RepackOperation : BaseEntity
    {
        [Key]
        public int RepackOperationId { get; set; }

        [Required]
        public int PackConversionId { get; set; }
        public virtual PackConversion PackConversion { get; set; } = null!;

        [Required]
        public int WarehouseId { get; set; }
        public virtual Warehouse Warehouse { get; set; } = null!;

        // Source stock consumed
        [Required]
        public int FromBatchId { get; set; }
        public virtual Batch FromBatch { get; set; } = null!;
        public int FromQuantity { get; set; }

        // Output stock produced (batch inherits number/expiry from source)
        [Required]
        public int ToBatchId { get; set; }
        public virtual Batch ToBatch { get; set; } = null!;
        public int ToQuantity { get; set; }

        [StringLength(500)]
        public string? Notes { get; set; }

        public DateTime OperationDate { get; set; } = DateTime.Now;
    }
}

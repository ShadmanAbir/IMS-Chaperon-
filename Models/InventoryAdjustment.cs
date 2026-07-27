using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace IMS.Models
{
    public enum AdjustmentType
    {
        Damaged,
        Transfer,
        Correction,
        LooseSackCreation
    }

    public enum AdjustmentReason
    {
        DamagedSack,
        QualityIssue,
        Expired,
        CountingError,
        DataEntryError,
        TransferBetweenWarehouses,
        LooseSackCreation,
        Other
    }

    public class InventoryAdjustment : BaseEntity
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int InventoryId { get; set; }
        public Inventory? Inventory { get; set; }

        [Required]
        public AdjustmentType Type { get; set; }

        [Required]
        public AdjustmentReason Reason { get; set; }

        [StringLength(500)]
        public string? Description { get; set; }

        // Original quantities before adjustment
        public decimal OriginalQuantityInKg { get; set; }
        public decimal OriginalQuantityInSacks25 { get; set; }
        public decimal OriginalQuantityInSacks50 { get; set; }
        public decimal OriginalQuantityInTons { get; set; }
        public int OriginalLooseSacks { get; set; }

        // Adjusted quantities (negative for reduction, positive for addition)
        public decimal AdjustedQuantityInKg { get; set; }
        public decimal AdjustedQuantityInSacks25 { get; set; }
        public decimal AdjustedQuantityInSacks50 { get; set; }
        public decimal AdjustedQuantityInTons { get; set; }
        public int AdjustedLooseSacks { get; set; }

        // Target warehouse for transfers (optional)
        public int? TargetWarehouseId { get; set; }
        public Warehouse? TargetWarehouse { get; set; }

        // New loose sack creation (if applicable)
        public int? NewLooseSackId { get; set; }
        public LooseSack? NewLooseSack { get; set; }

        [Required]
        [StringLength(100)]
        public string AdjustedBy { get; set; } = string.Empty;

        public DateTime AdjustmentDate { get; set; } = DateTime.Now;

        // Reference to related transaction (optional)
        public int? RelatedTransactionId { get; set; }
        public string? RelatedTransactionType { get; set; } // "Purchase", "Sale", etc.
    }
}
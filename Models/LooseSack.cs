using System.ComponentModel.DataAnnotations;

namespace IMS.Models
{
    public class LooseSack : BaseEntity
    {
        [Key]
        public int LooseSackId { get; set; }

        public int ProductId { get; set; }
        public virtual Product Product { get; set; } = null!;

        public int WarehouseId { get; set; }
        public virtual Warehouse Warehouse { get; set; } = null!;

        // Original sack information
        public int OriginalSackId { get; set; } // Reference to the original sack
        public SackType OriginalSackType { get; set; } // 25kg or 50kg

        // Current loose quantity in KG
        public decimal CurrentLooseKg { get; set; }

        // Original sack weight in KG
        public decimal OriginalSackWeightKg { get; set; }

        // Status tracking
        public LooseSackStatus Status { get; set; } = LooseSackStatus.Active;

        // When this loose sack was created
        public new DateTime CreatedDate { get; set; } = DateTime.UtcNow;

        // When this loose sack was fully consumed
        public DateTime? ConsumedDate { get; set; }

        // Additional tracking fields for opened sacks
        public decimal InitialLooseKg { get; set; } // Initial amount when sack was opened
        public decimal SoldKg { get; set; } // Total amount sold from this sack
        public DateTime? LastSoldDate { get; set; } // When the last sale occurred
        public int TimesSold { get; set; } // How many times this sack has been sold from
    }

    public enum SackType
    {
        Sack25 = 25,
        Sack50 = 50
    }

    public enum LooseSackStatus
    {
        Active = 1,      // Currently being sold from
        Consumed = 2,    // Fully consumed
        Reserved = 3     // Reserved for specific order
    }
}
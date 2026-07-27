using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace IMS.Models
{
    public class Inventory : BaseEntity
    {
        [Key]
        public int InventoryId { get; set; }

        [Required]
        public int ProductId { get; set; }
        public virtual Product Product { get; set; } = null!;

        [Required]
        public int WarehouseId { get; set; }
        public virtual Warehouse Warehouse { get; set; } = null!;

        // Current inventory quantities
        public decimal QuantityInKg { get; set; } = 0;
        public decimal QuantityInSacks25 { get; set; } = 0;
        public decimal QuantityInSacks50 { get; set; } = 0;
        public decimal QuantityInTons { get; set; } = 0;
        public int LooseSacks { get; set; } = 0;

        // Pricing information
        public decimal PricePerKg { get; set; } = 0;
        public decimal PricePerSack25 { get; set; } = 0;
        public decimal PricePerSack50 { get; set; } = 0;
        public decimal PricePerTon { get; set; } = 0;

        // Lot information
        public string? LotNumber { get; set; }
        public DateTime? ProductionDate { get; set; }
        public DateTime? ExpiryDate { get; set; }

        // Status
        public bool IsActive { get; set; } = true;

        // Navigation properties
        public virtual ICollection<InventoryTransaction> InventoryTransactions { get; set; } = new List<InventoryTransaction>();
    }
}
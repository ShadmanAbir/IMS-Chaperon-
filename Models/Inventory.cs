using System.ComponentModel.DataAnnotations;

namespace IMS.Models
{
    // Piece-based stock of a variant batch in a warehouse
    public class Inventory : BaseEntity
    {
        [Key]
        public int InventoryId { get; set; }

        [Required]
        public int ProductVariantId { get; set; }
        public virtual ProductVariant ProductVariant { get; set; } = null!;

        [Required]
        public int WarehouseId { get; set; }
        public virtual Warehouse Warehouse { get; set; } = null!;

        [Required]
        public int BatchId { get; set; }
        public virtual Batch Batch { get; set; } = null!;

        // Current quantity in pieces
        public int Quantity { get; set; } = 0;

        // Status
        public bool IsActive { get; set; } = true;

        // Navigation properties
        public virtual ICollection<InventoryTransaction> InventoryTransactions { get; set; } = new List<InventoryTransaction>();
    }
}

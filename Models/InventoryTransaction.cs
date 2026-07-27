using System.ComponentModel.DataAnnotations;

namespace IMS.Models
{
    public class InventoryTransaction : BaseEntity
    {
        [Key]
        public int TransactionId { get; set; }

        public int ProductVariantId { get; set; }
        public virtual ProductVariant ProductVariant { get; set; } = null!;

        public int? BatchId { get; set; }
        public virtual Batch? Batch { get; set; }

        public int WarehouseId { get; set; }
        public virtual Warehouse Warehouse { get; set; } = null!;

        [Required]
        public TransactionType Type { get; set; } // In/Out

        // Quantity in pieces
        public int Quantity { get; set; } = 0;

        [StringLength(500)]
        public string? Description { get; set; }

        public DateTime TransactionDate { get; set; } = DateTime.UtcNow;

        // Reference to purchase or sale transaction
        public int? PurchaseTransactionId { get; set; }
        public virtual PurchaseTransaction? PurchaseTransaction { get; set; }

        public int? SaleTransactionId { get; set; }
        public virtual SaleTransaction? SaleTransaction { get; set; }
    }

    public enum TransactionType
    {
        In = 1,   // Incoming (purchase, repack output, positive adjustment)
        Out = 2   // Outgoing (sale, repack input, negative adjustment)
    }
}

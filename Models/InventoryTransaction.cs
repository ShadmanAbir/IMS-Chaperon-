using System.ComponentModel.DataAnnotations;

namespace IMS.Models
{
    public class InventoryTransaction : BaseEntity
    {
        [Key]
        public int TransactionId { get; set; }

        public int ProductId { get; set; }
        public virtual Product Product { get; set; } = null!;

        public int WarehouseId { get; set; }
        public virtual Warehouse Warehouse { get; set; } = null!;

        [Required]
        public TransactionType Type { get; set; } // In/Out

        public decimal QuantityInKg { get; set; } = 0;
        public decimal QuantityInSacks25 { get; set; } = 0;
        public decimal QuantityInSacks50 { get; set; } = 0;
        public decimal QuantityInTons { get; set; } = 0;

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
        In = 1,   // Incoming (purchase)
        Out = 2   // Outgoing (sale)
    }
}
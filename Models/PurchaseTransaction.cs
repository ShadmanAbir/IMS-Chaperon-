using System.ComponentModel.DataAnnotations;

namespace IMS.Models
{
    public class PurchaseTransaction : BaseEntity
    {
        [Key]
        public int PurchaseId { get; set; }

        [Required]
        [StringLength(50)]
        public string PurchaseCode { get; set; } = string.Empty; // Unique purchase identifier

        public DateTime PurchaseDate { get; set; } = DateTime.UtcNow;

        [StringLength(500)]
        public string? Description { get; set; }

        public decimal TotalAmount { get; set; } = 0;
        public decimal OtherCosts { get; set; } = 0;
        public decimal Discount { get; set; } = 0;
        public decimal PaidAmount { get; set; } = 0;
        public decimal DueAmount => TotalAmount - PaidAmount;

        [StringLength(100)]
        public string? SupplierName { get; set; }

        [StringLength(200)]
        public string? SupplierAddress { get; set; }

        [Phone]
        [StringLength(20)]
        public string? SupplierPhone { get; set; }

        public PurchaseStatus Status { get; set; } = PurchaseStatus.Pending;

        public int VendorId { get; set; }
        public virtual Vendor Vendor { get; set; } = null!;

        public virtual ICollection<TransactionItem> TransactionItems { get; set; } = new List<TransactionItem>();
        public virtual ICollection<InventoryTransaction> InventoryTransactions { get; set; } = new List<InventoryTransaction>();
    }

    public enum PurchaseStatus
    {
        Pending = 1,
        Completed = 2,
        Cancelled = 3
    }
}
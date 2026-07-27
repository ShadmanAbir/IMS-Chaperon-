using System.ComponentModel.DataAnnotations;

namespace IMS.Models
{
    public class SaleTransaction : BaseEntity
    {
        [Key]
        public int SaleId { get; set; }

        [Required]
        [StringLength(50)]
        public string SaleCode { get; set; } = string.Empty; // Unique sale identifier

        public int CustomerId { get; set; }
        public virtual Customer Customer { get; set; } = null!;

        public DateTime SaleDate { get; set; } = DateTime.UtcNow;

        [StringLength(500)]
        public string? Description { get; set; }

        public decimal TotalAmount { get; set; } = 0;
        public decimal OtherCosts { get; set; } = 0;
        public decimal Discount { get; set; } = 0;
        public decimal PaidAmount { get; set; } = 0;
        public decimal DueAmount => TotalAmount - PaidAmount;

        public SaleStatus Status { get; set; } = SaleStatus.Completed; // Default to completed

        // Payment information
        public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;
        [StringLength(100)]
        public string? PaymentReference { get; set; }

        // Receipt information
        public bool ReceiptPrinted { get; set; } = false;
        public DateTime? ReceiptPrintedDate { get; set; }

        public virtual ICollection<TransactionItem> TransactionItems { get; set; } = new List<TransactionItem>();
        public virtual ICollection<InventoryTransaction> InventoryTransactions { get; set; } = new List<InventoryTransaction>();
    }

    public enum SaleStatus
    {
        Pending = 1,
        Completed = 2,
        Cancelled = 3
    }

    public enum PaymentMethod
    {
        Cash = 1,
        CreditCard = 2,
        BankTransfer = 3,
        MobilePayment = 4
    }
}
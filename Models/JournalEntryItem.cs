using System.ComponentModel.DataAnnotations;

namespace IMS.Models
{
    public class JournalEntryItem : BaseEntity
    {
        [Key]
        public int JournalEntryItemId { get; set; }

        public int JournalEntryId { get; set; }
        public virtual JournalEntry JournalEntry { get; set; } = null!;

        // Account types
        public AccountType AccountType { get; set; }

        // Amount (positive for debit, negative for credit)
        public decimal Amount { get; set; }

        [StringLength(500)]
        public string? Description { get; set; }

        // Reference (e.g., Customer, Vendor, Product)
        public int? ReferenceId { get; set; }
        public string? ReferenceType { get; set; } // "Customer", "Vendor", "Product"
    }

    public enum AccountType
    {
        Cash = 1,
        Bank = 2,
        AccountsReceivable = 3,
        AccountsPayable = 4,
        Inventory = 5,
        CostOfGoodsSold = 6,
        SalesRevenue = 7,
        PurchaseExpense = 8
    }
}
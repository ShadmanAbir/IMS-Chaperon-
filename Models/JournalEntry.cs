using System.ComponentModel.DataAnnotations;

namespace IMS.Models
{
    public class JournalEntry : BaseEntity
    {
        [Key]
        public int JournalEntryId { get; set; }

        [Required]
        [StringLength(50)]
        public string EntryCode { get; set; } = string.Empty;

        public DateTime EntryDate { get; set; } = DateTime.UtcNow;

        [StringLength(500)]
        public string? Description { get; set; }

        public JournalEntryType EntryType { get; set; }

        // Reference to transaction (Purchase/Sale)
        public int? ReferenceTransactionId { get; set; }
        public string ReferenceType { get; set; } = string.Empty; // "Purchase" or "Sale"

        public virtual ICollection<JournalEntryItem> JournalEntryItems { get; set; } = new List<JournalEntryItem>();
    }

    public enum JournalEntryType
    {
        Purchase = 1,
        Sale = 2,
        Payment = 3,
        Receipt = 4,
        Adjustment = 5
    }
}
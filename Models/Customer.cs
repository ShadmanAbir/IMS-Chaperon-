using System.ComponentModel.DataAnnotations;

namespace IMS.Models
{
    public class Customer : BaseEntity
    {
        [Key]
        public int CustomerId { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [StringLength(200)]
        public string Address { get; set; } = string.Empty;

        [Phone]
        [StringLength(20)]
        public string? PhoneNumber { get; set; }

        [EmailAddress]
        [StringLength(100)]
        public string? Email { get; set; }

        [StringLength(50)]
        public string? CustomerCode { get; set; } // Unique customer identifier

        public decimal TotalPurchaseAmount { get; set; } = 0;
        public decimal TotalDueAmount { get; set; } = 0;
        public decimal TotalAdvanceAmount { get; set; } = 0;
        
        public decimal CurrentBalance => TotalAdvanceAmount - TotalDueAmount;
        
        public virtual ICollection<SaleTransaction> Sales { get; set; } = new List<SaleTransaction>();
    }
}
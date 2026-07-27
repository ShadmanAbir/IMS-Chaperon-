using System.ComponentModel.DataAnnotations;

namespace IMS.Models
{
    public class Vendor : BaseEntity
    {
        [Key]
        public int VendorId { get; set; }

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
        public string? VendorCode { get; set; }

        [StringLength(200)]
        public string? ContactPerson { get; set; }
        [Phone]
        [StringLength(20)]
        public string? ContactPersonPhoneNumber { get; set; }

        public string Area { get; set; }

        public decimal TotalDueAmount { get; set; } = 0;
        public decimal TotalAdvanceAmount { get; set; } = 0;
        public decimal CurrentBalance => TotalAdvanceAmount - TotalDueAmount;
        public virtual ICollection<Product> Products { get; set; } = new List<Product>();
        public virtual ICollection<PurchaseTransaction> Purchases { get; set; } = new List<PurchaseTransaction>();
    }
}
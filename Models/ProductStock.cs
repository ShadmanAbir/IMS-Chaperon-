using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace IMS.Models
{
    public class ProductStock : BaseEntity
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int ProductId { get; set; }
        public virtual Product Product { get; set; } = null!;

        [Required]
        public int WarehouseId { get; set; }
        public virtual Warehouse Warehouse { get; set; } = null!;

        // Purchase information
        [Required]
        public int PurchaseId { get; set; }
        public virtual PurchaseTransaction Purchase { get; set; } = null!;

        // Stock details
        public decimal QuantityInKg { get; set; }
        public decimal QuantityInSacks25 { get; set; }
        public decimal QuantityInSacks50 { get; set; }
        public decimal QuantityInTons { get; set; }

        // Pricing at time of purchase
        public decimal PricePerKg { get; set; }
        public decimal PricePerSack25 { get; set; }
        public decimal PricePerSack50 { get; set; }
        public decimal PricePerTon { get; set; }

        // Lot information
        public string? LotNumber { get; set; }
        public DateTime? ProductionDate { get; set; }
        public DateTime? ExpiryDate { get; set; }

        // Current status
        public bool IsActive { get; set; } = true;
        public bool IsSoldOut { get; set; } = false;

        // Navigation properties
        public virtual ICollection<SaleTransaction> SaleTransactions { get; set; } = new List<SaleTransaction>();
    }
}
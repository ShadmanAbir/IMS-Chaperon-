using System.ComponentModel.DataAnnotations;

namespace IMS.ViewModels
{
    public class ProductStockViewModel
    {
        public int Id { get; set; }
        
        [Required]
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        
        [Required]
        public int WarehouseId { get; set; }
        public string WarehouseName { get; set; } = string.Empty;
        
        [Required]
        public int PurchaseId { get; set; }
        public string PurchaseReference { get; set; } = string.Empty;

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
        public bool IsActive { get; set; }
        public bool IsSoldOut { get; set; }

        public DateTime CreatedDate { get; set; }
    }
}
using System.ComponentModel.DataAnnotations;

namespace IMS.ViewModels
{
    public class InventoryViewModel
    {
        public int InventoryId { get; set; }
        
        [Required]
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        
        [Required]
        public int WarehouseId { get; set; }
        public string WarehouseName { get; set; } = string.Empty;

        // Current inventory quantities
        public decimal QuantityInKg { get; set; }
        public decimal QuantityInSacks25 { get; set; }
        public decimal QuantityInSacks50 { get; set; }
        public decimal QuantityInTons { get; set; }

        // Pricing information
        public decimal PricePerKg { get; set; }
        public decimal PricePerSack25 { get; set; }
        public decimal PricePerSack50 { get; set; }
        public decimal PricePerTon { get; set; }

        // Lot information
        public string? LotNumber { get; set; }
        public DateTime? ProductionDate { get; set; }
        public DateTime? ExpiryDate { get; set; }

        // Status
        public bool IsActive { get; set; }

        public DateTime CreatedDate { get; set; }
    }
}
using System.ComponentModel.DataAnnotations;

namespace IMS.ViewModels
{
    // One stock row: variant + batch + warehouse
    public class InventoryViewModel
    {
        public int InventoryId { get; set; }

        [Required]
        public int ProductVariantId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string VariantName { get; set; } = string.Empty;
        public string Sku { get; set; } = string.Empty;

        [Required]
        public int WarehouseId { get; set; }
        public string WarehouseName { get; set; } = string.Empty;

        public int BatchId { get; set; }
        public string BatchNumber { get; set; } = string.Empty;
        public DateTime? ExpiryDate { get; set; }
        public int? DaysToExpiry => ExpiryDate.HasValue ? (int)(ExpiryDate.Value.Date - DateTime.Today).TotalDays : null;
        public bool IsExpired => ExpiryDate.HasValue && ExpiryDate.Value.Date < DateTime.Today;

        // Current quantity in pieces
        public int Quantity { get; set; }

        public decimal SellingPrice { get; set; }
        public int ReorderLevel { get; set; }

        public bool IsActive { get; set; }

        public DateTime CreatedDate { get; set; }
    }
}

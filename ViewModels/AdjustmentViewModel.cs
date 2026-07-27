using IMS.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace IMS.ViewModels
{
    public class AdjustmentViewModel
    {
        public int InventoryId { get; set; }
        public int ProductVariantId { get; set; }
        public int BatchId { get; set; }
        public int WarehouseId { get; set; }
        public AdjustmentType Type { get; set; }
        public AdjustmentReason Reason { get; set; }
        public string? Description { get; set; }

        // Change in pieces (negative for reduction, positive for addition)
        public int QuantityChange { get; set; }

        // Current quantity before adjustment (display)
        public int CurrentQuantity { get; set; }

        // Dropdown data
        public List<SelectListItem> AdjustmentTypes { get; set; } = new();
        public List<SelectListItem> AdjustmentReasons { get; set; } = new();

        // For display purposes
        public string? ProductName { get; set; }
        public string? VariantName { get; set; }
        public string? BatchNumber { get; set; }
        public DateTime? ExpiryDate { get; set; }
        public string? WarehouseName { get; set; }
    }
}

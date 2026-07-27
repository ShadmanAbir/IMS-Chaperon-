using IMS.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace IMS.ViewModels
{
    public class AdjustmentViewModel
    {
        public int InventoryId { get; set; }
        public int WarehouseId { get; set; }
        public AdjustmentType Type { get; set; }
        public AdjustmentReason Reason { get; set; }
        public string? Description { get; set; }

        // Adjustment quantities (negative for reduction, positive for addition)
        public decimal AdjustedQuantityInKg { get; set; }
        public decimal AdjustedQuantityInSacks25 { get; set; }
        public decimal AdjustedQuantityInSacks50 { get; set; }
        public decimal AdjustedQuantityInTons { get; set; }
        public int AdjustedLooseSacks { get; set; }

        // Target warehouse for transfers
        public int? TargetWarehouseId { get; set; }

        // Dropdown data
        public List<Warehouse> Warehouses { get; set; } = new();
        public List<SelectListItem> AdjustmentTypes { get; set; } = new();
        public List<SelectListItem> AdjustmentReasons { get; set; } = new();

        // For display purposes
        public string? ProductName { get; set; }
        public string? LotNumber { get; set; }
        public string? WarehouseName { get; set; }
    }
}
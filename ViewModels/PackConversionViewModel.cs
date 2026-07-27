using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace IMS.ViewModels
{
    // Conversion rule, e.g. 2 x 5ml = 1 x 10ml
    public class PackConversionViewModel
    {
        public int PackConversionId { get; set; }

        [Required]
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;

        [Required]
        public int FromVariantId { get; set; }
        public string FromVariantName { get; set; } = string.Empty;

        [Required]
        [Range(1, int.MaxValue)]
        public int FromQuantity { get; set; } = 1;

        [Required]
        public int ToVariantId { get; set; }
        public string ToVariantName { get; set; } = string.Empty;

        [Required]
        [Range(1, int.MaxValue)]
        public int ToQuantity { get; set; } = 1;

        public bool IsActive { get; set; } = true;

        // Display: "2 x 5ml  ->  1 x 10ml"
        public string RuleText => $"{FromQuantity} x {FromVariantName}  =  {ToQuantity} x {ToVariantName}";
    }

    // Executes a repack based on a rule
    public class RepackViewModel
    {
        [Required]
        public int PackConversionId { get; set; }

        // false = From -> To (as defined), true = To -> From (reverse)
        public bool Reverse { get; set; }

        [Required]
        public int WarehouseId { get; set; }

        // Batch of the source variant to consume
        [Required]
        public int SourceBatchId { get; set; }

        // How many times the rule is applied
        [Required]
        [Range(1, int.MaxValue)]
        public int Multiplier { get; set; } = 1;

        [StringLength(500)]
        public string? Notes { get; set; }

        // Dropdown data
        public List<SelectListItem> Rules { get; set; } = new();
        public List<SelectListItem> Warehouses { get; set; } = new();
        public List<SelectListItem> SourceBatches { get; set; } = new();
    }

    // History row for executed repacks
    public class RepackHistoryViewModel
    {
        public int RepackOperationId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string FromVariantName { get; set; } = string.Empty;
        public int FromQuantity { get; set; }
        public string ToVariantName { get; set; } = string.Empty;
        public int ToQuantity { get; set; }
        public string WarehouseName { get; set; } = string.Empty;
        public string BatchNumber { get; set; } = string.Empty;
        public string? Notes { get; set; }
        public DateTime OperationDate { get; set; }
    }
}

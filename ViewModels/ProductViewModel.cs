using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace IMS.ViewModels
{
    public class ProductViewModel
    {
        public int ProductId { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Description { get; set; }

        [StringLength(50)]
        public string ProductCode { get; set; } = string.Empty; // Unique product identifier

        [StringLength(100)]
        public string? Brand { get; set; }

        [StringLength(100)]
        public string? Category { get; set; }

        public int VendorId { get; set; }
        public string? VendorName { get; set; }

        public bool IsActive { get; set; }

        // Image upload
        public IFormFile? ImageFile { get; set; }
        public string? ImagePath { get; set; }

        public DateTime CreatedDate { get; set; }

        public List<ProductVariantViewModel> Variants { get; set; } = new();
    }

    public class ProductVariantViewModel
    {
        public int ProductVariantId { get; set; }

        [Required]
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;

        [StringLength(50)]
        public string Sku { get; set; } = string.Empty; // Auto-generated if empty

        public string VariantName { get; set; } = string.Empty; // Auto-composed from attribute values

        public string? Barcode { get; set; }
        public string? BarcodeImagePath { get; set; }
        public string? QRCodeImagePath { get; set; }

        [Range(0, double.MaxValue)]
        public decimal PurchasePrice { get; set; }

        [Range(0, double.MaxValue)]
        public decimal SellingPrice { get; set; }

        [Range(0, int.MaxValue)]
        public int ReorderLevel { get; set; }

        public bool IsActive { get; set; } = true;

        // Selected ProductAttributeValueIds (one per attribute)
        public List<int> AttributeValueIds { get; set; } = new();

        // Display: "Size: 5ml, Shade: Red"
        public string AttributeSummary { get; set; } = string.Empty;

        // Current total stock in pieces (display only)
        public int TotalStock { get; set; }
    }
}

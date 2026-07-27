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
        
        public bool IsActive { get; set; }
        public string? Barcode { get; set; }
        
        // Image upload
        public IFormFile? ImageFile { get; set; }
        public string? ImagePath { get; set; }
        
        // Barcode and QR code
        public string? BarcodeImagePath { get; set; }
        public string? QRCodeImagePath { get; set; }
        
        public DateTime CreatedDate { get; set; }
    }
}
using System.ComponentModel.DataAnnotations;

namespace IMS.ViewModels
{
    public class CreateLooseSackViewModel
    {
        public int ProductId { get; set; }
        
        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;
        
        [StringLength(50)]
        public string ProductCode { get; set; } = string.Empty;
        
        public int WarehouseId { get; set; }
        public string WarehouseName { get; set; } = string.Empty;
        
        // Current inventory quantities
        public decimal QuantityInKg { get; set; }
        public decimal QuantityInSacks25 { get; set; }
        public decimal QuantityInSacks50 { get; set; }
        public decimal QuantityInTons { get; set; }
        
        public DateTime CreatedDate { get; set; }
    }
}
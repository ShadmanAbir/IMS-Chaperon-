using System.ComponentModel.DataAnnotations;

namespace IMS.ViewModels
{
    public class WarehouseViewModel
    {
        public int Id { get; set; }
        
        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;
        
        [StringLength(500)]
        public string? Description { get; set; }
        
        [StringLength(200)]
        public string? Location { get; set; }
        
        public decimal Capacity { get; set; } = 0; // Warehouse capacity in sacks
        
        public bool IsActive { get; set; } = true;
        
        public DateTime CreatedDate { get; set; }
    }
}
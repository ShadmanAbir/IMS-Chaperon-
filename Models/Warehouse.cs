using System.ComponentModel.DataAnnotations;

namespace IMS.Models
{
    public class Warehouse : BaseEntity
    {
        [Key]
        public int WarehouseId { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [StringLength(200)]
        public string Address { get; set; } = string.Empty;

        [StringLength(50)]
        public string Code { get; set; } = string.Empty; // Unique warehouse identifier

        [StringLength(200)]
        public string? Description { get; set; }

        public decimal Capacity { get; set; } = 0; // Warehouse capacity in storage units (pieces)

        public bool IsActive { get; set; } = true;

        public virtual ICollection<Inventory> Inventories { get; set; } = new List<Inventory>();
    }
}
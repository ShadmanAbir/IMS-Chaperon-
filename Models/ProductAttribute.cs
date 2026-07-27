using System.ComponentModel.DataAnnotations;

namespace IMS.Models
{
    // Admin-defined attribute catalog (e.g. Size, Shade, Type)
    public class ProductAttribute : BaseEntity
    {
        [Key]
        public int ProductAttributeId { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        public virtual ICollection<ProductAttributeValue> Values { get; set; } = new List<ProductAttributeValue>();
    }

    // A selectable value of an attribute (e.g. Size = 5ml, 10ml; Shade = Red)
    public class ProductAttributeValue : BaseEntity
    {
        [Key]
        public int ProductAttributeValueId { get; set; }

        [Required]
        public int ProductAttributeId { get; set; }
        public virtual ProductAttribute Attribute { get; set; } = null!;

        [Required]
        [StringLength(100)]
        public string Value { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        public virtual ICollection<VariantAttributeValue> VariantAttributeValues { get; set; } = new List<VariantAttributeValue>();
    }
}

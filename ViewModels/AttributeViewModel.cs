using System.ComponentModel.DataAnnotations;

namespace IMS.ViewModels
{
    public class AttributeViewModel
    {
        public int ProductAttributeId { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        public List<AttributeValueViewModel> Values { get; set; } = new();
    }

    public class AttributeValueViewModel
    {
        public int ProductAttributeValueId { get; set; }

        public int ProductAttributeId { get; set; }
        public string AttributeName { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string Value { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;
    }
}

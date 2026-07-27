namespace IMS.ViewModels
{
    public class UnitConversionViewModel
    {
        public int UnitConversionId { get; set; }
        public string UnitName { get; set; } = string.Empty;
        public string UnitSymbol { get; set; } = string.Empty;
        public decimal ConversionToKg { get; set; }
        public bool CanBuy { get; set; }
        public bool CanSell { get; set; }
        public string? Description { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedDate { get; set; }
    }
}
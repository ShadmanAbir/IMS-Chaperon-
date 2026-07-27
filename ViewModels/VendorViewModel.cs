namespace IMS.ViewModels
{
    public class VendorViewModel
    {
        public int VendorId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string? PhoneNumber { get; set; }
        public string? Email { get; set; }
        public string? VendorCode { get; set; }
        public string? ContactPerson { get; set; }
        public decimal TotalDueAmount { get; set; }
        public decimal TotalAdvanceAmount { get; set; }
        public decimal CurrentBalance => TotalAdvanceAmount - TotalDueAmount;
        public DateTime CreatedDate { get; set; }
    }
}
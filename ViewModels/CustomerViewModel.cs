namespace IMS.ViewModels
{
    public class CustomerViewModel
    {
        public int CustomerId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string? PhoneNumber { get; set; }
        public string? Email { get; set; }
        public string? CustomerCode { get; set; }
        public decimal TotalPurchaseAmount { get; set; }
        public decimal TotalDueAmount { get; set; }
        public decimal TotalAdvanceAmount { get; set; }
        public decimal CurrentBalance => TotalAdvanceAmount - TotalDueAmount;
        public DateTime CreatedDate { get; set; }
    }
}
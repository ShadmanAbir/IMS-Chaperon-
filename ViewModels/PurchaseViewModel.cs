namespace IMS.ViewModels
{
    public class PurchaseViewModel
    {
        public int PurchaseId { get; set; }
        public string PurchaseCode { get; set; } = string.Empty;
        public int VendorId { get; set; }
        public string VendorName { get; set; } = string.Empty;
        public decimal VendorTotalDueAmount { get; set; } = 0;
        public decimal VendorTotalAdvanceAmount { get; set; } = 0;
        public decimal VendorCurrentBalance { get; set; } = 0;
        public DateTime PurchaseDate { get; set; }
        public string? Description { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal OtherCosts { get; set; }
        public decimal Discount { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal DueAmount => TotalAmount - PaidAmount;
        public PurchaseStatus Status { get; set; }
        public DateTime CreatedDate { get; set; }
        public List<PurchaseItemViewModel> PurchaseItems { get; set; } = new();
    }

    public class PurchaseItemViewModel
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public int UnitConversionId { get; set; }
        public string UnitName { get; set; } = string.Empty;
        public int WarehouseId { get; set; }
        public string WarehouseName { get; set; } = string.Empty;
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public string? LotNumber { get; set; }
        public decimal SubTotal => Quantity * UnitPrice;
    }

    public enum PurchaseStatus
    {
        Pending = 1,
        Completed = 2,
        Cancelled = 3
    }
}
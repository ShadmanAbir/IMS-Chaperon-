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
        public int ProductVariantId { get; set; }
        public string VariantName { get; set; } = string.Empty; // "Product - variant" for display
        public int WarehouseId { get; set; }
        public string WarehouseName { get; set; } = string.Empty;
        public int Quantity { get; set; } // Pieces
        public decimal UnitPrice { get; set; }

        // Batch info for this purchase line
        public string BatchNumber { get; set; } = string.Empty;
        public DateTime? ExpiryDate { get; set; }
        public DateTime? ManufactureDate { get; set; }

        public decimal SubTotal => Quantity * UnitPrice;
    }

    public enum PurchaseStatus
    {
        Pending = 1,
        Completed = 2,
        Cancelled = 3
    }
}

namespace IMS.ViewModels
{
    public class SaleViewModel
    {
        public int SaleId { get; set; }
        public string SaleCode { get; set; } = string.Empty;
        public int CustomerId { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public decimal CustomerTotalDueAmount { get; set; } = 0;
        public decimal CustomerTotalAdvanceAmount { get; set; } = 0;
        public decimal CustomerCurrentBalance { get; set; } = 0;
        public DateTime SaleDate { get; set; }
        public string? Description { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal OtherCosts { get; set; }
        public decimal Discount { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal DueAmount => TotalAmount - PaidAmount;
        public SaleStatus Status { get; set; }
        public PaymentMethod PaymentMethod { get; set; }
        public string? PaymentReference { get; set; }
        public bool ReceiptPrinted { get; set; }
        public DateTime? ReceiptPrintedDate { get; set; }
        public DateTime CreatedDate { get; set; }
        public List<SaleItemViewModel> SaleItems { get; set; } = new();
    }

    public class SaleItemViewModel
    {
        public int ProductVariantId { get; set; }
        public string VariantName { get; set; } = string.Empty; // "Product - variant" for display
        public int WarehouseId { get; set; }
        public string WarehouseName { get; set; } = string.Empty;

        // Null = auto-allocate FEFO (earliest expiry first); set = manual batch override
        public int? BatchId { get; set; }
        public string? BatchNumber { get; set; }
        public DateTime? ExpiryDate { get; set; }

        public int Quantity { get; set; } // Pieces
        public decimal UnitPrice { get; set; }
        public decimal PurchasePrice { get; set; } // For display only
        public decimal SubTotal => Quantity * UnitPrice;
    }

    public enum SaleStatus
    {
        Pending = 1,
        Completed = 2,
        Cancelled = 3
    }

    public enum PaymentMethod
    {
        Cash = 1,
        CreditCard = 2,
        BankTransfer = 3,
        MobilePayment = 4
    }
}

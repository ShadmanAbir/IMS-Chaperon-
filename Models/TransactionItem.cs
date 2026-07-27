using System.ComponentModel.DataAnnotations;

namespace IMS.Models
{
    public class TransactionItem : BaseEntity
    {
        [Key]
        public int TransactionItemId { get; set; }

        public int TransactionId { get; set; } // Either PurchaseId or SaleId
        public string TransactionType { get; set; } = string.Empty; // "Purchase" or "Sale"

        public int ProductVariantId { get; set; }
        public virtual ProductVariant ProductVariant { get; set; } = null!;

        // Batch this line touches (created on purchase, consumed on sale)
        public int? BatchId { get; set; }
        public virtual Batch? Batch { get; set; }

        public int WarehouseId { get; set; } // Warehouse where this item is stored
        public virtual Warehouse Warehouse { get; set; } = null!;

        // Quantity in pieces
        public int Quantity { get; set; } = 0;

        // Price per piece
        public decimal UnitPrice { get; set; } = 0;

        public decimal SubTotal => Quantity * UnitPrice;

        [StringLength(500)]
        public string? Description { get; set; }
    }
}

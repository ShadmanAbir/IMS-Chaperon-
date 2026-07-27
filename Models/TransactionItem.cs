using System.ComponentModel.DataAnnotations;

namespace IMS.Models
{
    public class TransactionItem : BaseEntity
    {
        [Key]
        public int TransactionItemId { get; set; }

        public int TransactionId { get; set; } // Either PurchaseId or SaleId
        public string TransactionType { get; set; } = string.Empty; // "Purchase" or "Sale"

        public int ProductId { get; set; }
        public virtual Product Product { get; set; } = null!;

        // Quantities in different units
        public decimal QuantityInKg { get; set; } = 0;
        public decimal QuantityInSacks25 { get; set; } = 0;
        public decimal QuantityInSacks50 { get; set; } = 0;
        public decimal QuantityInTons { get; set; } = 0;

        // Unit prices
        public decimal UnitPricePerKg { get; set; } = 0;
        public decimal UnitPricePerSack25 { get; set; } = 0;
        public decimal UnitPricePerSack50 { get; set; } = 0;
        public decimal UnitPricePerTon { get; set; } = 0;

        // Selected unit for this transaction item
        public UnitType SelectedUnit { get; set; } = UnitType.Kg;

        // Simple quantity property for easier access
        public decimal Quantity { get; set; } = 0;

        // Calculated amounts
        public int UnitConversionId { get; set; }
        public virtual UnitConversion UnitConversion { get; set; } = null!;

        public int WarehouseId { get; set; } // Warehouse where this item is stored
        public virtual Warehouse Warehouse { get; set; } = null!;

        public bool IsLooseSack { get; set; } = false;

        public decimal UnitPrice => GetUnitPrice();
        public decimal SubTotal => CalculateSubTotal();

        [StringLength(500)]
        public string? Description { get; set; }
        
        [StringLength(100)]
        public string? LotNumber { get; set; }

        // Method to get the unit price based on selected unit
        private decimal GetUnitPrice()
        {
            return SelectedUnit switch
            {
                UnitType.Kg => UnitPricePerKg,
                UnitType.Sack25 => UnitPricePerSack25,
                UnitType.Sack50 => UnitPricePerSack50,
                UnitType.Ton => UnitPricePerTon,
                _ => UnitPricePerKg
            };
        }

        // Method to calculate sub total based on selected unit and quantity
        private decimal CalculateSubTotal()
        {
            decimal quantity = SelectedUnit switch
            {
                UnitType.Kg => QuantityInKg,
                UnitType.Sack25 => QuantityInSacks25,
                UnitType.Sack50 => QuantityInSacks50,
                UnitType.Ton => QuantityInTons,
                _ => QuantityInKg
            };

            return quantity * GetUnitPrice();
        }
    }

    public enum UnitType
    {
        Kg = 1,
        Sack25 = 2,  // 25kg sack
        Sack50 = 3,  // 50kg sack
        Ton = 4
    }
}
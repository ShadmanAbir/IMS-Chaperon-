using IMS.Models;
using Microsoft.EntityFrameworkCore;

namespace IMS.Data
{
    public class DatabaseSeeder
    {
        private readonly ApplicationDbContext _context;

        public DatabaseSeeder(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task SeedAsync()
        {
            // Clear existing data
            await ClearAllDataAsync();
            
            // Seed data in correct order
            await SeedUnitConversionsAsync();
            await SeedWarehousesAsync();
            await SeedCustomersAsync();
            await SeedVendorsAsync();
            await SeedProductsAsync();
            await SeedSampleTransactionsAsync();
            await SeedSampleAdjustmentsAsync();
            
            await _context.SaveChangesAsync();
        }

        private async Task ClearAllDataAsync()
        {
            // Delete in reverse order of dependencies
            _context.SaleTransactions.RemoveRange(_context.SaleTransactions);
            _context.PurchaseTransactions.RemoveRange(_context.PurchaseTransactions);
            _context.InventoryTransactions.RemoveRange(_context.InventoryTransactions);
            _context.Inventories.RemoveRange(_context.Inventories);
            _context.Products.RemoveRange(_context.Products);
            _context.Customers.RemoveRange(_context.Customers);
            _context.Vendors.RemoveRange(_context.Vendors);
            _context.Warehouses.RemoveRange(_context.Warehouses);
            
            await _context.SaveChangesAsync();
        }

        private async Task SeedUnitConversionsAsync()
        {
            var unitConversions = new List<UnitConversion>
            {
                new UnitConversion { UnitName = "Kilogram", UnitSymbol = "KG", ConversionToKg = 1, CanBuy = true, CanSell = true, UnitType = UnitTypeEnum.Weight },
                new UnitConversion { UnitName = "25kg Sack", UnitSymbol = "S25", ConversionToKg = 25, CanBuy = true, CanSell = true, UnitType = UnitTypeEnum.Weight },
                new UnitConversion { UnitName = "50kg Sack", UnitSymbol = "S50", ConversionToKg = 50, CanBuy = true, CanSell = true, UnitType = UnitTypeEnum.Weight },
                new UnitConversion { UnitName = "Ton", UnitSymbol = "TON", ConversionToKg = 1000, CanBuy = true, CanSell = false, UnitType = UnitTypeEnum.Weight }
            };

            _context.UnitConversions.AddRange(unitConversions);
            await _context.SaveChangesAsync();
        }

        private async Task SeedWarehousesAsync()
        {
            var warehouses = new List<Warehouse>
            {
                new Warehouse 
                { 
                    Name = "Main Warehouse", 
                    Code = "WH001", 
                    Address = "123 Main St, City", 
                    Capacity = 1000000, 
                    Description = "Primary storage facility",
                    IsActive = true,
                    CreatedDate = DateTime.UtcNow,
                    CreatedBy = 1
                },
                new Warehouse 
                { 
                    Name = "Secondary Warehouse", 
                    Code = "WH002", 
                    Address = "456 Industrial Ave, City", 
                    Capacity = 500000, 
                    Description = "Secondary storage facility",
                    IsActive = true,
                    CreatedDate = DateTime.UtcNow,
                    CreatedBy = 1
                }
            };

            _context.Warehouses.AddRange(warehouses);
            await _context.SaveChangesAsync();
        }

        private async Task SeedCustomersAsync()
        {
            var customers = new List<Customer>
            {
                new Customer 
                { 
                    Name = "ABC Rice Traders", 
                    CustomerCode = "CUST001", 
                    Address = "789 Market St, City", 
                    PhoneNumber = "123-456-7890", 
                    Email = "abc@traders.com",
                    IsDeleted = false,
                    CreatedDate = DateTime.UtcNow,
                    CreatedBy = 1
                },
                new Customer 
                { 
                    Name = "XYZ Supermarket", 
                    CustomerCode = "CUST002", 
                    Address = "321 Retail Blvd, City", 
                    PhoneNumber = "987-654-3210", 
                    Email = "xyz@supermarket.com",
                    IsDeleted = false,
                    CreatedDate = DateTime.UtcNow,
                    CreatedBy = 1
                }
            };

            _context.Customers.AddRange(customers);
            await _context.SaveChangesAsync();
        }

        private async Task SeedVendorsAsync()
        {
            var vendors = new List<Vendor>
            {
                new Vendor 
                { 
                    Name = "Premium Rice Suppliers", 
                    VendorCode = "VEND001", 
                    Address = "111 Supplier Rd, City", 
                    PhoneNumber = "555-123-4567", 
                    Email = "info@premiumrice.com",
                    ContactPerson = "John Smith",
                    IsDeleted = false,
                    CreatedDate = DateTime.UtcNow,
                    CreatedBy = 1
                },
                new Vendor 
                { 
                    Name = "Quality Grain Co.", 
                    VendorCode = "VEND002", 
                    Address = "222 Grain Ave, City", 
                    PhoneNumber = "555-987-6543", 
                    Email = "sales@qualitygrain.com",
                    ContactPerson = "Jane Doe",
                    IsDeleted = false,
                    CreatedDate = DateTime.UtcNow,
                    CreatedBy = 1
                }
            };

            _context.Vendors.AddRange(vendors);
            await _context.SaveChangesAsync();
        }

        private async Task SeedProductsAsync()
        {
            var products = new List<Product>
            {
                new Product 
                { 
                    Name = "Basmati Rice", 
                    ProductCode = "PRD001", 
                    Description = "Premium quality basmati rice",
                    IsActive = true,
                    CreatedDate = DateTime.UtcNow,
                    CreatedBy = 1
                },
                new Product 
                { 
                    Name = "Sella Rice", 
                    ProductCode = "PRD002", 
                    Description = "Steam treated rice",
                    IsActive = true,
                    CreatedDate = DateTime.UtcNow,
                    CreatedBy = 1
                },
                new Product 
                { 
                    Name = "Steam Rice", 
                    ProductCode = "PRD003", 
                    Description = "Steam parboiled rice",
                    IsActive = true,
                    CreatedDate = DateTime.UtcNow,
                    CreatedBy = 1
                }
            };

            _context.Products.AddRange(products);
            await _context.SaveChangesAsync();
        }

        private async Task SeedSampleTransactionsAsync()
        {
            var mainWarehouse = await _context.Warehouses.FirstAsync(w => w.Code == "WH001");
            var products = await _context.Products.ToListAsync();
            var vendors = await _context.Vendors.ToListAsync();
            var unitConversions = await _context.UnitConversions.ToListAsync();
            
            // Create sample purchase
            var purchase = new PurchaseTransaction
            {
                PurchaseCode = "PUR20260219001",
                PurchaseDate = DateTime.UtcNow.AddDays(-5),
                VendorId = vendors.First().VendorId,
                Description = "Initial rice stock purchase",
                TotalAmount = 150000,
                PaidAmount = 100000,
                Status = PurchaseStatus.Completed,
                CreatedDate = DateTime.UtcNow.AddDays(-5),
                CreatedBy = 1
            };

            // Add purchase items
            var kgUnit = unitConversions.First(u => u.UnitSymbol == "KG");
            var purchaseItems = new List<TransactionItem>
            {
                new TransactionItem
                {
                    ProductId = products[0].ProductId,
                    UnitConversionId = kgUnit.UnitConversionId,
                    Quantity = 1000,
                    UnitPricePerKg = 50,
                    WarehouseId = mainWarehouse.WarehouseId,
                    SelectedUnit = UnitType.Kg,
                    CreatedDate = DateTime.UtcNow.AddDays(-5)
                },
                new TransactionItem
                {
                    ProductId = products[1].ProductId,
                    UnitConversionId = kgUnit.UnitConversionId,
                    Quantity = 1500,
                    UnitPricePerKg = 45,
                    WarehouseId = mainWarehouse.WarehouseId,
                    SelectedUnit = UnitType.Kg,
                    CreatedDate = DateTime.UtcNow.AddDays(-5)
                }
            };

            purchase.TransactionItems = purchaseItems;
            _context.PurchaseTransactions.Add(purchase);
            
            // Save purchase first to get the PurchaseId
            await _context.SaveChangesAsync();

            // Now create inventory records and transactions
            foreach (var item in purchaseItems)
            {
                var inventory = new Inventory
                {
                    ProductId = item.ProductId,
                    WarehouseId = item.WarehouseId,
                    QuantityInKg = item.Quantity * item.UnitConversion.ConversionToKg,
                    QuantityInSacks25 = (item.Quantity * item.UnitConversion.ConversionToKg) / 25,
                    QuantityInSacks50 = (item.Quantity * item.UnitConversion.ConversionToKg) / 50,
                    QuantityInTons = (item.Quantity * item.UnitConversion.ConversionToKg) / 1000,
                    PricePerKg = item.UnitPricePerKg,
                    PricePerSack25 = item.UnitPricePerKg * 25,
                    PricePerSack50 = item.UnitPricePerKg * 50,
                    PricePerTon = item.UnitPricePerKg * 1000,
                    IsActive = true,
                    CreatedDate = DateTime.UtcNow.AddDays(-5),
                    CreatedBy = 1
                };

                _context.Inventories.Add(inventory);
                await _context.SaveChangesAsync(); // Save inventory to get InventoryId

                // Create inventory transaction
                var inventoryTransaction = new InventoryTransaction
                {
                    ProductId = item.ProductId,
                    WarehouseId = item.WarehouseId,
                    Type = TransactionType.In,
                    QuantityInKg = item.Quantity * item.UnitConversion.ConversionToKg,
                    Description = $"Purchase: {purchase.PurchaseCode}",
                    TransactionDate = DateTime.UtcNow.AddDays(-5),
                    PurchaseTransactionId = purchase.PurchaseId,
                    CreatedDate = DateTime.UtcNow.AddDays(-5),
                    CreatedBy = 1
                };

                _context.InventoryTransactions.Add(inventoryTransaction);
            }

            await _context.SaveChangesAsync();
        }

        private async Task SeedSampleAdjustmentsAsync()
        {
            // Get some existing records to create adjustments
            var inventories = await _context.Inventories.ToListAsync();
            var warehouses = await _context.Warehouses.ToListAsync();

            if (inventories.Any())
            {
                var sampleAdjustments = new List<InventoryAdjustment>
                {
                    new InventoryAdjustment
                    {
                        InventoryId = inventories.First().InventoryId,
                        Type = AdjustmentType.Damaged,
                        Reason = AdjustmentReason.DamagedSack,
                        Description = "Damaged rice sack found during inspection",
                        OriginalQuantityInKg = inventories.First().QuantityInKg,
                        OriginalQuantityInSacks25 = inventories.First().QuantityInSacks25,
                        OriginalQuantityInSacks50 = inventories.First().QuantityInSacks50,
                        OriginalQuantityInTons = inventories.First().QuantityInTons,
                        OriginalLooseSacks = inventories.First().LooseSacks,
                        AdjustedQuantityInKg = -50, // Reduce by 50kg
                        AdjustedQuantityInSacks25 = 0,
                        AdjustedQuantityInSacks50 = 0,
                        AdjustedQuantityInTons = 0,
                        AdjustedLooseSacks = 0,
                        AdjustedBy = "System Admin",
                        AdjustmentDate = DateTime.UtcNow.AddDays(-2),
                        CreatedDate = DateTime.UtcNow.AddDays(-2),
                        CreatedBy = 1
                    },
                    new InventoryAdjustment
                    {
                        InventoryId = inventories.First().InventoryId,
                        Type = AdjustmentType.Correction,
                        Reason = AdjustmentReason.CountingError,
                        Description = "Correction of counting error discovered during audit",
                        OriginalQuantityInKg = inventories.First().QuantityInKg - 50, // Previous adjustment applied
                        OriginalQuantityInSacks25 = inventories.First().QuantityInSacks25,
                        OriginalQuantityInSacks50 = inventories.First().QuantityInSacks50,
                        OriginalQuantityInTons = inventories.First().QuantityInTons,
                        OriginalLooseSacks = inventories.First().LooseSacks,
                        AdjustedQuantityInKg = 10, // Add back 10kg
                        AdjustedQuantityInSacks25 = 0,
                        AdjustedQuantityInSacks50 = 0,
                        AdjustedQuantityInTons = 0,
                        AdjustedLooseSacks = 0,
                        AdjustedBy = "System Admin",
                        AdjustmentDate = DateTime.UtcNow.AddDays(-1),
                        CreatedDate = DateTime.UtcNow.AddDays(-1),
                        CreatedBy = 1
                    }
                };

                _context.InventoryAdjustments.AddRange(sampleAdjustments);
                await _context.SaveChangesAsync();
            }
        }
    }
}
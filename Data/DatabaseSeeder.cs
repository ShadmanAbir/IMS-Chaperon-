using IMS.Models;
using Microsoft.EntityFrameworkCore;

namespace IMS.Data
{
    // Seeds cosmetics demo data: attribute catalog, products with variants,
    // batches with staggered expiries, stock, a pack-conversion rule and samples.
    public class DatabaseSeeder
    {
        private readonly ApplicationDbContext _context;

        public DatabaseSeeder(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task SeedAsync()
        {
            await ClearAllDataAsync();

            await SeedWarehousesAsync();
            await SeedCustomersAsync();
            await SeedVendorsAsync();
            await SeedAttributesAsync();
            await SeedProductsAndVariantsAsync();
            await SeedBatchesAndStockAsync();
            await SeedPackConversionsAsync();
            await SeedSampleAdjustmentAsync();

            await _context.SaveChangesAsync();
        }

        private async Task ClearAllDataAsync()
        {
            // Delete in reverse order of dependencies
            _context.RepackOperations.RemoveRange(_context.RepackOperations);
            _context.InventoryAdjustments.RemoveRange(_context.InventoryAdjustments);
            _context.InventoryTransactions.RemoveRange(_context.InventoryTransactions);
            _context.TransactionItems.RemoveRange(_context.TransactionItems);
            _context.SaleTransactions.RemoveRange(_context.SaleTransactions);
            _context.PurchaseTransactions.RemoveRange(_context.PurchaseTransactions);
            _context.Inventories.RemoveRange(_context.Inventories);
            _context.PackConversions.RemoveRange(_context.PackConversions);
            _context.Batches.RemoveRange(_context.Batches);
            _context.VariantAttributeValues.RemoveRange(_context.VariantAttributeValues);
            _context.ProductVariants.RemoveRange(_context.ProductVariants);
            _context.Products.RemoveRange(_context.Products);
            _context.ProductAttributeValues.RemoveRange(_context.ProductAttributeValues);
            _context.ProductAttributes.RemoveRange(_context.ProductAttributes);
            _context.Customers.RemoveRange(_context.Customers);
            _context.Vendors.RemoveRange(_context.Vendors);
            _context.Warehouses.RemoveRange(_context.Warehouses);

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
                    Address = "123 Beauty Avenue, Glam City",
                    Capacity = 100000,
                    Description = "Primary storage facility",
                    IsActive = true,
                    CreatedDate = DateTime.UtcNow,
                    CreatedBy = 1
                },
                new Warehouse
                {
                    Name = "Outlet Store",
                    Code = "WH002",
                    Address = "45 Mall Road, Glam City",
                    Capacity = 20000,
                    Description = "Retail outlet backroom stock",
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
                    Name = "Glow Beauty Shop",
                    CustomerCode = "CUST001",
                    Address = "789 Market St, Glam City",
                    PhoneNumber = "123-456-7890",
                    Email = "orders@glowbeauty.com",
                    IsDeleted = false,
                    CreatedDate = DateTime.UtcNow,
                    CreatedBy = 1
                },
                new Customer
                {
                    Name = "City Cosmetics Mart",
                    CustomerCode = "CUST002",
                    Address = "321 Retail Blvd, Glam City",
                    PhoneNumber = "987-654-3210",
                    Email = "purchasing@citycosmetics.com",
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
                    Name = "Chaperon Labs",
                    VendorCode = "VEND001",
                    Address = "111 Supplier Rd, Glam City",
                    Area = "Glam City",
                    PhoneNumber = "555-123-4567",
                    Email = "sales@chaperonlabs.com",
                    ContactPerson = "John Smith",
                    IsDeleted = false,
                    CreatedDate = DateTime.UtcNow,
                    CreatedBy = 1
                },
                new Vendor
                {
                    Name = "Beauty Source Ltd.",
                    VendorCode = "VEND002",
                    Address = "222 Cosmo Ave, Glam City",
                    Area = "Glam City",
                    PhoneNumber = "555-987-6543",
                    Email = "info@beautysource.com",
                    ContactPerson = "Jane Doe",
                    IsDeleted = false,
                    CreatedDate = DateTime.UtcNow,
                    CreatedBy = 1
                }
            };

            _context.Vendors.AddRange(vendors);
            await _context.SaveChangesAsync();
        }

        private async Task SeedAttributesAsync()
        {
            var size = new ProductAttribute
            {
                Name = "Size",
                IsActive = true,
                CreatedDate = DateTime.UtcNow,
                CreatedBy = 1,
                Values = new List<ProductAttributeValue>
                {
                    new ProductAttributeValue { Value = "5ml", IsActive = true, CreatedDate = DateTime.UtcNow, CreatedBy = 1 },
                    new ProductAttributeValue { Value = "10ml", IsActive = true, CreatedDate = DateTime.UtcNow, CreatedBy = 1 },
                    new ProductAttributeValue { Value = "30ml", IsActive = true, CreatedDate = DateTime.UtcNow, CreatedBy = 1 },
                    new ProductAttributeValue { Value = "50ml", IsActive = true, CreatedDate = DateTime.UtcNow, CreatedBy = 1 }
                }
            };

            var shade = new ProductAttribute
            {
                Name = "Shade",
                IsActive = true,
                CreatedDate = DateTime.UtcNow,
                CreatedBy = 1,
                Values = new List<ProductAttributeValue>
                {
                    new ProductAttributeValue { Value = "Red", IsActive = true, CreatedDate = DateTime.UtcNow, CreatedBy = 1 },
                    new ProductAttributeValue { Value = "Nude Pink", IsActive = true, CreatedDate = DateTime.UtcNow, CreatedBy = 1 },
                    new ProductAttributeValue { Value = "Coral", IsActive = true, CreatedDate = DateTime.UtcNow, CreatedBy = 1 }
                }
            };

            var type = new ProductAttribute
            {
                Name = "Type",
                IsActive = true,
                CreatedDate = DateTime.UtcNow,
                CreatedBy = 1,
                Values = new List<ProductAttributeValue>
                {
                    new ProductAttributeValue { Value = "Matte", IsActive = true, CreatedDate = DateTime.UtcNow, CreatedBy = 1 },
                    new ProductAttributeValue { Value = "Glossy", IsActive = true, CreatedDate = DateTime.UtcNow, CreatedBy = 1 }
                }
            };

            _context.ProductAttributes.AddRange(size, shade, type);
            await _context.SaveChangesAsync();
        }

        private async Task SeedProductsAndVariantsAsync()
        {
            var vendor1 = await _context.Vendors.FirstAsync(v => v.VendorCode == "VEND001");
            var vendor2 = await _context.Vendors.FirstAsync(v => v.VendorCode == "VEND002");

            var values = await _context.ProductAttributeValues.Include(v => v.Attribute).ToListAsync();
            var size5 = values.First(v => v.Attribute.Name == "Size" && v.Value == "5ml");
            var size10 = values.First(v => v.Attribute.Name == "Size" && v.Value == "10ml");
            var size30 = values.First(v => v.Attribute.Name == "Size" && v.Value == "30ml");
            var size50 = values.First(v => v.Attribute.Name == "Size" && v.Value == "50ml");
            var shadeRed = values.First(v => v.Attribute.Name == "Shade" && v.Value == "Red");
            var shadeNude = values.First(v => v.Attribute.Name == "Shade" && v.Value == "Nude Pink");
            var typeMatte = values.First(v => v.Attribute.Name == "Type" && v.Value == "Matte");

            var lipstick = new Product
            {
                Name = "Velvet Lipstick",
                ProductCode = "PRD001",
                Description = "Long-wear velvet finish lipstick",
                Brand = "Chaperon",
                Category = "Lipstick",
                VendorId = vendor1.VendorId,
                IsActive = true,
                CreatedDate = DateTime.UtcNow,
                CreatedBy = 1,
                Variants = new List<ProductVariant>
                {
                    new ProductVariant
                    {
                        Sku = "PRD001-V001",
                        VariantName = "5ml / Red / Matte",
                        Barcode = "2000000000017",
                        PurchasePrice = 250,
                        SellingPrice = 450,
                        ReorderLevel = 20,
                        IsActive = true,
                        CreatedDate = DateTime.UtcNow,
                        CreatedBy = 1,
                        AttributeValues = new List<VariantAttributeValue>
                        {
                            new VariantAttributeValue { ProductAttributeValueId = size5.ProductAttributeValueId, CreatedDate = DateTime.UtcNow },
                            new VariantAttributeValue { ProductAttributeValueId = shadeRed.ProductAttributeValueId, CreatedDate = DateTime.UtcNow },
                            new VariantAttributeValue { ProductAttributeValueId = typeMatte.ProductAttributeValueId, CreatedDate = DateTime.UtcNow }
                        }
                    },
                    new ProductVariant
                    {
                        Sku = "PRD001-V002",
                        VariantName = "5ml / Nude Pink / Matte",
                        Barcode = "2000000000024",
                        PurchasePrice = 250,
                        SellingPrice = 450,
                        ReorderLevel = 20,
                        IsActive = true,
                        CreatedDate = DateTime.UtcNow,
                        CreatedBy = 1,
                        AttributeValues = new List<VariantAttributeValue>
                        {
                            new VariantAttributeValue { ProductAttributeValueId = size5.ProductAttributeValueId, CreatedDate = DateTime.UtcNow },
                            new VariantAttributeValue { ProductAttributeValueId = shadeNude.ProductAttributeValueId, CreatedDate = DateTime.UtcNow },
                            new VariantAttributeValue { ProductAttributeValueId = typeMatte.ProductAttributeValueId, CreatedDate = DateTime.UtcNow }
                        }
                    }
                }
            };

            var perfume = new Product
            {
                Name = "Rose Perfume",
                ProductCode = "PRD002",
                Description = "Eau de parfum with rose and musk notes",
                Brand = "Chaperon",
                Category = "Fragrance",
                VendorId = vendor2.VendorId,
                IsActive = true,
                CreatedDate = DateTime.UtcNow,
                CreatedBy = 1,
                Variants = new List<ProductVariant>
                {
                    new ProductVariant
                    {
                        Sku = "PRD002-V001",
                        VariantName = "10ml",
                        Barcode = "2000000000031",
                        PurchasePrice = 400,
                        SellingPrice = 700,
                        ReorderLevel = 15,
                        IsActive = true,
                        CreatedDate = DateTime.UtcNow,
                        CreatedBy = 1,
                        AttributeValues = new List<VariantAttributeValue>
                        {
                            new VariantAttributeValue { ProductAttributeValueId = size10.ProductAttributeValueId, CreatedDate = DateTime.UtcNow }
                        }
                    },
                    new ProductVariant
                    {
                        Sku = "PRD002-V002",
                        VariantName = "50ml",
                        Barcode = "2000000000048",
                        PurchasePrice = 1800,
                        SellingPrice = 3200,
                        ReorderLevel = 5,
                        IsActive = true,
                        CreatedDate = DateTime.UtcNow,
                        CreatedBy = 1,
                        AttributeValues = new List<VariantAttributeValue>
                        {
                            new VariantAttributeValue { ProductAttributeValueId = size50.ProductAttributeValueId, CreatedDate = DateTime.UtcNow }
                        }
                    }
                }
            };

            var serum = new Product
            {
                Name = "Hydra Face Serum",
                ProductCode = "PRD003",
                Description = "Hyaluronic acid hydrating serum",
                Brand = "Chaperon",
                Category = "Skincare",
                VendorId = vendor2.VendorId,
                IsActive = true,
                CreatedDate = DateTime.UtcNow,
                CreatedBy = 1,
                Variants = new List<ProductVariant>
                {
                    new ProductVariant
                    {
                        Sku = "PRD003-V001",
                        VariantName = "30ml",
                        Barcode = "2000000000055",
                        PurchasePrice = 600,
                        SellingPrice = 1100,
                        ReorderLevel = 10,
                        IsActive = true,
                        CreatedDate = DateTime.UtcNow,
                        CreatedBy = 1,
                        AttributeValues = new List<VariantAttributeValue>
                        {
                            new VariantAttributeValue { ProductAttributeValueId = size30.ProductAttributeValueId, CreatedDate = DateTime.UtcNow }
                        }
                    }
                }
            };

            _context.Products.AddRange(lipstick, perfume, serum);
            await _context.SaveChangesAsync();
        }

        private async Task SeedBatchesAndStockAsync()
        {
            var mainWarehouse = await _context.Warehouses.FirstAsync(w => w.Code == "WH001");
            var outlet = await _context.Warehouses.FirstAsync(w => w.Code == "WH002");
            var vendor1 = await _context.Vendors.FirstAsync(v => v.VendorCode == "VEND001");
            var variants = await _context.ProductVariants.ToListAsync();

            var lipRed = variants.First(v => v.Sku == "PRD001-V001");
            var lipNude = variants.First(v => v.Sku == "PRD001-V002");
            var perfume10 = variants.First(v => v.Sku == "PRD002-V001");
            var perfume50 = variants.First(v => v.Sku == "PRD002-V002");
            var serum30 = variants.First(v => v.Sku == "PRD003-V001");

            var today = DateTime.Today;

            // Staggered expiries: expired, expiring soon (20d), mid (60d), long (300d), no expiry
            var batches = new List<Batch>
            {
                new Batch { ProductVariantId = lipRed.ProductVariantId, BatchNumber = "LIP-2401", ManufactureDate = today.AddMonths(-14), ExpiryDate = today.AddDays(-10), IsActive = true, CreatedDate = DateTime.UtcNow, CreatedBy = 1 },
                new Batch { ProductVariantId = lipRed.ProductVariantId, BatchNumber = "LIP-2405", ManufactureDate = today.AddMonths(-10), ExpiryDate = today.AddDays(20), IsActive = true, CreatedDate = DateTime.UtcNow, CreatedBy = 1 },
                new Batch { ProductVariantId = lipNude.ProductVariantId, BatchNumber = "LIP-2408", ManufactureDate = today.AddMonths(-6), ExpiryDate = today.AddDays(60), IsActive = true, CreatedDate = DateTime.UtcNow, CreatedBy = 1 },
                new Batch { ProductVariantId = perfume10.ProductVariantId, BatchNumber = "PERF-2410", ManufactureDate = today.AddMonths(-4), ExpiryDate = today.AddDays(300), IsActive = true, CreatedDate = DateTime.UtcNow, CreatedBy = 1 },
                new Batch { ProductVariantId = perfume50.ProductVariantId, BatchNumber = "PERF-2411", ManufactureDate = today.AddMonths(-3), ExpiryDate = today.AddDays(300), IsActive = true, CreatedDate = DateTime.UtcNow, CreatedBy = 1 },
                new Batch { ProductVariantId = serum30.ProductVariantId, BatchNumber = "SER-2412", ManufactureDate = today.AddMonths(-2), ExpiryDate = null, IsActive = true, CreatedDate = DateTime.UtcNow, CreatedBy = 1 }
            };

            _context.Batches.AddRange(batches);
            await _context.SaveChangesAsync();

            // Stock rows per (variant, warehouse, batch) with quantities in pieces
            var stock = new (Batch Batch, Warehouse Warehouse, int Qty)[]
            {
                (batches[0], mainWarehouse, 12),   // expired lipstick red
                (batches[1], mainWarehouse, 80),   // lipstick red expiring soon
                (batches[1], outlet, 25),
                (batches[2], mainWarehouse, 60),   // lipstick nude
                (batches[3], mainWarehouse, 100),  // perfume 10ml
                (batches[4], mainWarehouse, 10),   // perfume 50ml
                (batches[5], outlet, 40)           // serum, no expiry
            };

            // Record the stock as a completed opening purchase
            var purchase = new PurchaseTransaction
            {
                PurchaseCode = $"PUR{DateTime.Now:yyyyMMdd}001",
                PurchaseDate = DateTime.UtcNow.AddDays(-5),
                VendorId = vendor1.VendorId,
                Description = "Opening stock purchase",
                Status = PurchaseStatus.Completed,
                CreatedDate = DateTime.UtcNow.AddDays(-5),
                CreatedBy = 1
            };

            foreach (var (batch, warehouse, qty) in stock)
            {
                var variant = variants.First(v => v.ProductVariantId == batch.ProductVariantId);

                purchase.TransactionItems.Add(new TransactionItem
                {
                    TransactionType = "Purchase",
                    ProductVariantId = batch.ProductVariantId,
                    BatchId = batch.BatchId,
                    WarehouseId = warehouse.WarehouseId,
                    Quantity = qty,
                    UnitPrice = variant.PurchasePrice,
                    CreatedDate = DateTime.UtcNow.AddDays(-5)
                });

                _context.Inventories.Add(new Inventory
                {
                    ProductVariantId = batch.ProductVariantId,
                    WarehouseId = warehouse.WarehouseId,
                    BatchId = batch.BatchId,
                    Quantity = qty,
                    IsActive = true,
                    CreatedDate = DateTime.UtcNow.AddDays(-5),
                    CreatedBy = 1
                });

                purchase.InventoryTransactions.Add(new InventoryTransaction
                {
                    ProductVariantId = batch.ProductVariantId,
                    BatchId = batch.BatchId,
                    WarehouseId = warehouse.WarehouseId,
                    Type = TransactionType.In,
                    Quantity = qty,
                    Description = "Opening stock purchase",
                    TransactionDate = DateTime.UtcNow.AddDays(-5),
                    CreatedDate = DateTime.UtcNow.AddDays(-5),
                    CreatedBy = 1
                });
            }

            purchase.TotalAmount = purchase.TransactionItems.Sum(i => i.SubTotal);
            purchase.PaidAmount = purchase.TotalAmount;

            _context.PurchaseTransactions.Add(purchase);
            await _context.SaveChangesAsync();
        }

        private async Task SeedPackConversionsAsync()
        {
            var perfume = await _context.Products.Include(p => p.Variants).FirstAsync(p => p.ProductCode == "PRD002");
            var from10 = perfume.Variants.First(v => v.Sku == "PRD002-V001");
            var to50 = perfume.Variants.First(v => v.Sku == "PRD002-V002");

            // 5 x 10ml = 1 x 50ml (repack works in both directions)
            _context.PackConversions.Add(new PackConversion
            {
                ProductId = perfume.ProductId,
                FromVariantId = from10.ProductVariantId,
                FromQuantity = 5,
                ToVariantId = to50.ProductVariantId,
                ToQuantity = 1,
                IsActive = true,
                CreatedDate = DateTime.UtcNow,
                CreatedBy = 1
            });

            await _context.SaveChangesAsync();
        }

        private async Task SeedSampleAdjustmentAsync()
        {
            // Write off the expired lipstick batch in the main warehouse
            var inventory = await _context.Inventories
                .Include(i => i.Batch)
                .FirstOrDefaultAsync(i => i.Batch.BatchNumber == "LIP-2401");

            if (inventory == null)
            {
                return;
            }

            _context.InventoryAdjustments.Add(new InventoryAdjustment
            {
                ProductVariantId = inventory.ProductVariantId,
                BatchId = inventory.BatchId,
                WarehouseId = inventory.WarehouseId,
                Type = AdjustmentType.Expired,
                Reason = AdjustmentReason.Expired,
                Description = "Expired batch write-off (2 pcs found unsellable)",
                OriginalQuantity = inventory.Quantity,
                QuantityChange = -2,
                AdjustedBy = "System Admin",
                AdjustmentDate = DateTime.UtcNow.AddDays(-1),
                CreatedDate = DateTime.UtcNow.AddDays(-1),
                CreatedBy = 1
            });

            inventory.Quantity -= 2;

            _context.InventoryTransactions.Add(new InventoryTransaction
            {
                ProductVariantId = inventory.ProductVariantId,
                BatchId = inventory.BatchId,
                WarehouseId = inventory.WarehouseId,
                Type = TransactionType.Out,
                Quantity = 2,
                Description = "Adjustment: expired write-off",
                TransactionDate = DateTime.UtcNow.AddDays(-1),
                CreatedDate = DateTime.UtcNow.AddDays(-1),
                CreatedBy = 1
            });

            await _context.SaveChangesAsync();
        }
    }
}

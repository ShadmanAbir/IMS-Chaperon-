using AutoMapper;
using IMS.Data;
using IMS.Models;
using IMS.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace IMS.Services
{
    public class TransactionService
    {
        private readonly ApplicationDbContext _context;
        private readonly IMapper _mapper;
        private readonly ProductService _productService;
        private readonly UnitConversionService _unitConversionService;
        private readonly InventoryService _inventoryService;

        public TransactionService(ApplicationDbContext context, IMapper mapper,
            ProductService productService, UnitConversionService unitConversionService, InventoryService inventoryService)
        {
            _context = context;
            _mapper = mapper;
            _productService = productService;
            _unitConversionService = unitConversionService;
            _inventoryService = inventoryService;
        }

        // Purchase Methods
        public async Task<IEnumerable<PurchaseViewModel>> GetAllPurchasesAsync()
        {
            var purchases = await _context.PurchaseTransactions
                .Include(p => p.Vendor)
                .Include(p => p.TransactionItems)
                    .ThenInclude(ti => ti.Product)
                .Include(p => p.TransactionItems)
                    .ThenInclude(ti => ti.UnitConversion)
                .ToListAsync();
            return _mapper.Map<IEnumerable<PurchaseViewModel>>(purchases);
        }

        public async Task<PurchaseViewModel?> GetPurchaseByIdAsync(int id)
        {
            var purchase = await _context.PurchaseTransactions
                .Include(p => p.Vendor)
                .Include(p => p.TransactionItems)
                    .ThenInclude(ti => ti.Product)
                .Include(p => p.TransactionItems)
                    .ThenInclude(ti => ti.UnitConversion)
                .FirstOrDefaultAsync(p => p.PurchaseId == id);
            
            if (purchase == null) return null;
            
            var purchaseVm = _mapper.Map<PurchaseViewModel>(purchase);
            
            // Populate vendor balance information
            purchaseVm.VendorTotalDueAmount = purchase.Vendor.TotalDueAmount;
            purchaseVm.VendorTotalAdvanceAmount = purchase.Vendor.TotalAdvanceAmount;
            purchaseVm.VendorCurrentBalance = purchase.Vendor.TotalAdvanceAmount - purchase.Vendor.TotalDueAmount;
            
            return purchaseVm;
        }

        public async Task<PurchaseViewModel> CreatePurchaseAsync(PurchaseViewModel purchaseVm)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var purchase = _mapper.Map<PurchaseTransaction>(purchaseVm);
                purchase.CreatedDate = DateTime.UtcNow;
                
                if (string.IsNullOrEmpty(purchase.PurchaseCode))
                {
                    purchase.PurchaseCode = $"PUR{DateTime.Now:yyyyMMddHHmmss}";
                }

                // Set created date for transaction items
                foreach (var item in purchase.TransactionItems)
                {
                    item.CreatedDate = DateTime.UtcNow;
                }

                _context.PurchaseTransactions.Add(purchase);
                await _context.SaveChangesAsync();

                // Process inventory and accounting entries
                await ProcessPurchaseInventoryAsync(purchase);
                await CreatePurchaseJournalEntryAsync(purchase);
                
                // Update vendor balance based on payment
                await UpdateVendorBalanceAsync(purchase.VendorId, purchase.TotalAmount, purchase.PaidAmount);

                await transaction.CommitAsync();
                return _mapper.Map<PurchaseViewModel>(purchase);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        private async Task ProcessPurchaseInventoryAsync(PurchaseTransaction purchase)
        {
            try
            {
                foreach (var item in purchase.TransactionItems)
                {
                    // Convert quantity to KG using unit conversion
                    var unitConversion = await _unitConversionService.GetUnitConversionByIdAsync(item.UnitConversionId);
                    if (unitConversion == null)
                        throw new InvalidOperationException("Unit conversion not found");

                    var kgQuantity = item.Quantity * unitConversion.ConversionToKg;

                    // Get the product
                    var product = await _context.Products.FindAsync(item.ProductId);
                    if (product == null)
                        throw new InvalidOperationException("Product not found");

                    // Use the warehouse ID from the transaction item
                    int warehouseId = item.WarehouseId;
                    if (warehouseId <= 0)
                        throw new InvalidOperationException("Warehouse must be selected for each purchase item");

                    // Get or create inventory record for this product and warehouse
                    var inventory = await _context.Inventories
                        .FirstOrDefaultAsync(i => i.ProductId == item.ProductId && i.WarehouseId == warehouseId);
                    
                    if (inventory == null)
                    {
                        // Create new inventory record
                        inventory = new Inventory
                        {
                            ProductId = item.ProductId,
                            WarehouseId = warehouseId,
                            QuantityInKg = 0,
                            QuantityInSacks25 = 0,
                            QuantityInSacks50 = 0,
                            QuantityInTons = 0,
                            // Calculate adjusted unit price including other costs and discount
                            PricePerKg = (item.UnitPrice * unitConversion.ConversionToKg + (purchase.OtherCosts / purchase.TransactionItems.Sum(ti => ti.Quantity * unitConversion.ConversionToKg)) - (purchase.Discount / purchase.TransactionItems.Sum(ti => ti.Quantity * unitConversion.ConversionToKg))) / unitConversion.ConversionToKg,
                            PricePerSack25 = (item.UnitPrice * unitConversion.ConversionToKg + (purchase.OtherCosts / purchase.TransactionItems.Sum(ti => ti.Quantity * unitConversion.ConversionToKg)) - (purchase.Discount / purchase.TransactionItems.Sum(ti => ti.Quantity * unitConversion.ConversionToKg))) * 25 / unitConversion.ConversionToKg,
                            PricePerSack50 = (item.UnitPrice * unitConversion.ConversionToKg + (purchase.OtherCosts / purchase.TransactionItems.Sum(ti => ti.Quantity * unitConversion.ConversionToKg)) - (purchase.Discount / purchase.TransactionItems.Sum(ti => ti.Quantity * unitConversion.ConversionToKg))) * 50 / unitConversion.ConversionToKg,
                            PricePerTon = (item.UnitPrice * unitConversion.ConversionToKg + (purchase.OtherCosts / purchase.TransactionItems.Sum(ti => ti.Quantity * unitConversion.ConversionToKg)) - (purchase.Discount / purchase.TransactionItems.Sum(ti => ti.Quantity * unitConversion.ConversionToKg))) * 1000 / unitConversion.ConversionToKg,
                            LotNumber = item.LotNumber, // Add lot number from TransactionItem
                            IsActive = true
                        };
                        _context.Inventories.Add(inventory);
                    }
                    else
                    {
                        // Update lot number if provided and adjust prices
                        if (!string.IsNullOrEmpty(item.LotNumber))
                        {
                            inventory.LotNumber = item.LotNumber;
                        }
                        
                        // Update prices with new calculations
                        inventory.PricePerKg = (item.UnitPrice * unitConversion.ConversionToKg + (purchase.OtherCosts / purchase.TransactionItems.Sum(ti => ti.Quantity * unitConversion.ConversionToKg)) - (purchase.Discount / purchase.TransactionItems.Sum(ti => ti.Quantity * unitConversion.ConversionToKg))) / unitConversion.ConversionToKg;
                        inventory.PricePerSack25 = inventory.PricePerKg * 25;
                        inventory.PricePerSack50 = inventory.PricePerKg * 50;
                        inventory.PricePerTon = inventory.PricePerKg * 1000;
                    }

                    // Update inventory in the Inventory table
                    inventory.QuantityInKg += kgQuantity;
                    inventory.QuantityInSacks25 = inventory.QuantityInKg / 25; // Standard conversion
                    inventory.QuantityInSacks50 = inventory.QuantityInKg / 50; // Standard conversion
                    inventory.QuantityInTons = inventory.QuantityInKg / 1000; // Standard conversion

                    // Create inventory transaction
                    var inventoryTransaction = new InventoryTransaction
                    {
                        ProductId = item.ProductId,
                        WarehouseId = warehouseId,
                        Type = TransactionType.In,
                        QuantityInKg = kgQuantity,
                        Description = $"Purchase: {purchase.PurchaseCode}",
                        TransactionDate = DateTime.UtcNow,
                        PurchaseTransactionId = purchase.PurchaseId,
                        CreatedDate = DateTime.UtcNow
                    };

                    _context.InventoryTransactions.Add(inventoryTransaction);
                }

                // Don't save changes here - let the calling method handle it
                // await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                // Log the exception
                Console.WriteLine($"Error processing purchase inventory: {ex.Message}");
                Console.WriteLine($"Stack trace: {ex.StackTrace}");
                throw;
            }
        }

        private async Task CreatePurchaseJournalEntryAsync(PurchaseTransaction purchase)
        {
            var journalEntry = new JournalEntry
            {
                EntryCode = $"JE{DateTime.Now:yyyyMMddHHmmss}",
                EntryDate = DateTime.UtcNow,
                Description = $"Purchase: {purchase.PurchaseCode}",
                EntryType = JournalEntryType.Purchase,
                ReferenceTransactionId = purchase.PurchaseId,
                ReferenceType = "Purchase",
                CreatedDate = DateTime.UtcNow
            };

            _context.JournalEntries.Add(journalEntry);
            await _context.SaveChangesAsync();

            // Create journal entry items (double-entry accounting)
            var totalAmount = purchase.TransactionItems.Sum(ti => ti.Quantity * ti.UnitPrice);

            // Debit: Inventory (increase)
            var inventoryDebit = new JournalEntryItem
            {
                JournalEntryId = journalEntry.JournalEntryId,
                AccountType = AccountType.Inventory,
                Amount = totalAmount,
                Description = "Inventory purchase",
                ReferenceId = purchase.VendorId,
                ReferenceType = "Vendor",
                CreatedDate = DateTime.UtcNow
            };

            // Credit: Accounts Payable (increase liability) or Cash/Bank (decrease asset)
            var creditAccount = purchase.PaidAmount >= totalAmount ? AccountType.Cash : AccountType.AccountsPayable;
            var creditAmount = purchase.PaidAmount >= totalAmount ? totalAmount : totalAmount - purchase.PaidAmount;

            var accountsCredit = new JournalEntryItem
            {
                JournalEntryId = journalEntry.JournalEntryId,
                AccountType = creditAccount,
                Amount = -creditAmount, // Negative for credit
                Description = creditAccount == AccountType.Cash ? "Cash payment for purchase" : "Accounts payable for purchase",
                ReferenceId = purchase.VendorId,
                ReferenceType = "Vendor",
                CreatedDate = DateTime.UtcNow
            };

            _context.JournalEntryItems.Add(inventoryDebit);
            _context.JournalEntryItems.Add(accountsCredit);

            // If partial payment was made
            if (purchase.PaidAmount > 0 && purchase.PaidAmount < totalAmount)
            {
                var cashPayment = new JournalEntryItem
                {
                    JournalEntryId = journalEntry.JournalEntryId,
                    AccountType = AccountType.Cash,
                    Amount = -purchase.PaidAmount, // Negative for credit
                    Description = "Partial cash payment for purchase",
                    ReferenceId = purchase.VendorId,
                    ReferenceType = "Vendor",
                    CreatedDate = DateTime.UtcNow
                };

                var apReduction = new JournalEntryItem
                {
                    JournalEntryId = journalEntry.JournalEntryId,
                    AccountType = AccountType.AccountsPayable,
                    Amount = -purchase.PaidAmount, // Negative for credit (reducing liability)
                    Description = "Reduction of accounts payable",
                    ReferenceId = purchase.VendorId,
                    ReferenceType = "Vendor",
                    CreatedDate = DateTime.UtcNow
                };

                _context.JournalEntryItems.Add(cashPayment);
                _context.JournalEntryItems.Add(apReduction);
            }

            await _context.SaveChangesAsync();
        }

        public async Task<PurchaseViewModel> UpdatePurchaseAsync(PurchaseViewModel purchaseVm)
        {
            var purchase = await _context.PurchaseTransactions
                .Include(p => p.TransactionItems)
                .FirstOrDefaultAsync(p => p.PurchaseId == purchaseVm.PurchaseId);
            if (purchase == null)
                throw new InvalidOperationException("Purchase not found");

            _mapper.Map(purchaseVm, purchase);
            await _context.SaveChangesAsync();
            
            return _mapper.Map<PurchaseViewModel>(purchase);
        }

        public async Task<bool> DeletePurchaseAsync(int id)
        {
            var purchase = await _context.PurchaseTransactions.FindAsync(id);
            if (purchase == null) return false;

            _context.PurchaseTransactions.Remove(purchase);
            await _context.SaveChangesAsync();
            return true;
        }

        // Sale Methods
        public async Task<IEnumerable<SaleViewModel>> GetAllSalesAsync()
        {
            var sales = await _context.SaleTransactions
                .Include(s => s.Customer)
                .Include(s => s.TransactionItems)
                    .ThenInclude(ti => ti.Product)
                .Include(s => s.TransactionItems)
                    .ThenInclude(ti => ti.UnitConversion)
                .ToListAsync();
            return _mapper.Map<IEnumerable<SaleViewModel>>(sales);
        }

        public async Task<SaleViewModel?> GetSaleByIdAsync(int id)
        {
            var sale = await _context.SaleTransactions
                .Include(s => s.Customer)
                .Include(s => s.TransactionItems)
                    .ThenInclude(ti => ti.Product)
                .Include(s => s.TransactionItems)
                    .ThenInclude(ti => ti.UnitConversion)
                .FirstOrDefaultAsync(s => s.SaleId == id);
            
            if (sale == null) return null;
            
            var saleVm = _mapper.Map<SaleViewModel>(sale);
            
            // Populate customer balance information
            saleVm.CustomerTotalDueAmount = sale.Customer.TotalDueAmount;
            saleVm.CustomerTotalAdvanceAmount = sale.Customer.TotalAdvanceAmount;
            saleVm.CustomerCurrentBalance = sale.Customer.TotalAdvanceAmount - sale.Customer.TotalDueAmount;
            
            return saleVm;
        }

        public async Task<SaleViewModel> CreateSaleAsync(SaleViewModel saleVm)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var sale = _mapper.Map<SaleTransaction>(saleVm);
                sale.CreatedDate = DateTime.UtcNow;
                
                if (string.IsNullOrEmpty(sale.SaleCode))
                {
                    sale.SaleCode = $"SL{DateTime.Now:yyyyMMddHHmmss}";
                }

                // Set created date for transaction items
                foreach (var item in sale.TransactionItems)
                {
                    item.CreatedDate = DateTime.UtcNow;
                }

                _context.SaleTransactions.Add(sale);
                await _context.SaveChangesAsync();

                // Process inventory and accounting entries
                await ProcessSaleInventoryAsync(sale);
                await CreateSaleJournalEntryAsync(sale);

                // Update customer balance based on payment
                await UpdateCustomerBalanceAsync(sale.CustomerId, sale.TotalAmount, sale.PaidAmount);
                
                await transaction.CommitAsync();
                return _mapper.Map<SaleViewModel>(sale);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        private async Task ProcessSaleInventoryAsync(SaleTransaction sale)
        {
            foreach (var item in sale.TransactionItems)
            {
                // Convert quantity to KG using unit conversion
                var kgQuantity = await _unitConversionService.ConvertToKgAsync(item.Quantity, item.UnitConversionId);

                // Use the warehouse ID from the transaction item
                int warehouseId = item.WarehouseId;
                if (warehouseId <= 0)
                    throw new InvalidOperationException("Warehouse must be selected for each sale item");

                // Get inventory for the product in the specified warehouse
                var inventory = await _context.Inventories
                    .FirstOrDefaultAsync(i => i.ProductId == item.ProductId && i.WarehouseId == warehouseId);
                
                if (inventory == null)
                    throw new InvalidOperationException($"No inventory found for product {item.ProductId} in warehouse {warehouseId}");
                    
                if (inventory.QuantityInKg < kgQuantity)
                {
                    // Check if we can fulfill from loose sacks
                    if (item.IsLooseSack)
                    {
                        await ProcessLooseSackSaleAsync(item.ProductId, kgQuantity, warehouseId);
                    }
                    else
                    {
                        throw new InvalidOperationException($"Insufficient inventory for product {item.ProductId} in warehouse {warehouseId}. Available: {inventory.QuantityInKg}kg, Required: {kgQuantity}kg");
                    }
                }
                else
                {
                    // Update inventory in the Inventory table
                    inventory.QuantityInKg -= kgQuantity;
                    inventory.QuantityInSacks25 = inventory.QuantityInKg / 25; // Standard conversion
                    inventory.QuantityInSacks50 = inventory.QuantityInKg / 50; // Standard conversion
                    inventory.QuantityInTons = inventory.QuantityInKg / 1000; // Standard conversion
                }

                // Create inventory transaction
                var inventoryTransaction = new InventoryTransaction
                {
                    ProductId = item.ProductId,
                    WarehouseId = warehouseId,
                    Type = TransactionType.Out,
                    QuantityInKg = kgQuantity,
                    Description = $"Sale: {sale.SaleCode}",
                    TransactionDate = DateTime.UtcNow,
                    SaleTransactionId = sale.SaleId,
                    CreatedDate = DateTime.UtcNow
                };

                _context.InventoryTransactions.Add(inventoryTransaction);
            }

            // Don't save changes here - let the calling method handle it
            // await _context.SaveChangesAsync();
        }

        private async Task ProcessLooseSackSaleAsync(int productId, decimal kgQuantity, int warehouseId)
        {
            // Get available loose sacks for this product in the specified warehouse
            var looseSacks = await _context.LooseSacks
                .Where(ls => ls.ProductId == productId && 
                           ls.WarehouseId == warehouseId &&
                           ls.Status == LooseSackStatus.Active && 
                           ls.CurrentLooseKg > 0)
                .OrderBy(ls => ls.CreatedDate)
                .ToListAsync();

            decimal remainingQuantity = kgQuantity;

            foreach (var looseSack in looseSacks)
            {
                if (remainingQuantity <= 0) break;

                if (looseSack.CurrentLooseKg >= remainingQuantity)
                {
                    // This sack can fulfill the remaining quantity
                    looseSack.CurrentLooseKg -= remainingQuantity;
                    looseSack.SoldKg += remainingQuantity; // Track sold amount
                    looseSack.TimesSold++; // Increment sale count
                    looseSack.LastSoldDate = DateTime.UtcNow; // Update last sale date
                    remainingQuantity = 0;
                }
                else
                {
                    // Use up this entire sack
                    remainingQuantity -= looseSack.CurrentLooseKg;
                    looseSack.SoldKg += looseSack.CurrentLooseKg; // Track sold amount
                    looseSack.TimesSold++; // Increment sale count
                    looseSack.LastSoldDate = DateTime.UtcNow; // Update last sale date
                    looseSack.CurrentLooseKg = 0;
                    looseSack.Status = LooseSackStatus.Consumed;
                    looseSack.ConsumedDate = DateTime.UtcNow;
                }

                _context.LooseSacks.Update(looseSack);
            }

            if (remainingQuantity > 0)
            {
                throw new InvalidOperationException($"Insufficient loose sack inventory. Still need {remainingQuantity}kg");
            }

            await _context.SaveChangesAsync();
        }

        private async Task CreateSaleJournalEntryAsync(SaleTransaction sale)
        {
            var journalEntry = new JournalEntry
            {
                EntryCode = $"JE{DateTime.Now:yyyyMMddHHmmss}",
                EntryDate = DateTime.UtcNow,
                Description = $"Sale: {sale.SaleCode}",
                EntryType = JournalEntryType.Sale,
                ReferenceTransactionId = sale.SaleId,
                ReferenceType = "Sale",
                CreatedDate = DateTime.UtcNow
            };

            _context.JournalEntries.Add(journalEntry);
            await _context.SaveChangesAsync();

            // Create journal entry items (double-entry accounting)
            var totalAmount = sale.TransactionItems.Sum(ti => ti.Quantity * ti.UnitPrice);

            // Debit: Cash/Bank/Accounts Receivable (increase asset) or Accounts Receivable (increase asset)
            var debitAccount = sale.PaidAmount >= totalAmount ? 
                (sale.PaymentMethod == IMS.Models.PaymentMethod.Cash ? AccountType.Cash : AccountType.Bank) : 
                AccountType.AccountsReceivable;
            
            var debitAmount = sale.PaidAmount >= totalAmount ? totalAmount : sale.PaidAmount;

            var cashDebit = new JournalEntryItem
            {
                JournalEntryId = journalEntry.JournalEntryId,
                AccountType = debitAccount,
                Amount = debitAmount,
                Description = debitAccount == AccountType.AccountsReceivable ? 
                    "Accounts receivable from sale" : 
                    $"Cash/Bank receipt for sale ({sale.PaymentMethod})",
                ReferenceId = sale.CustomerId,
                ReferenceType = "Customer",
                CreatedDate = DateTime.UtcNow
            };

            // Credit: Sales Revenue (increase revenue)
            var salesCredit = new JournalEntryItem
            {
                JournalEntryId = journalEntry.JournalEntryId,
                AccountType = AccountType.SalesRevenue,
                Amount = -totalAmount, // Negative for credit
                Description = "Sales revenue",
                ReferenceId = sale.CustomerId,
                ReferenceType = "Customer",
                CreatedDate = DateTime.UtcNow
            };

            // Debit: Cost of Goods Sold (increase expense)
            var cogsDebit = new JournalEntryItem
            {
                JournalEntryId = journalEntry.JournalEntryId,
                AccountType = AccountType.CostOfGoodsSold,
                Amount = CalculateCostOfGoodsSold(sale),
                Description = "Cost of goods sold",
                ReferenceId = sale.CustomerId,
                ReferenceType = "Customer",
                CreatedDate = DateTime.UtcNow
            };

            // Credit: Inventory (decrease asset)
            var inventoryCredit = new JournalEntryItem
            {
                JournalEntryId = journalEntry.JournalEntryId,
                AccountType = AccountType.Inventory,
                Amount = -CalculateCostOfGoodsSold(sale), // Negative for credit
                Description = "Inventory reduction for sale",
                ReferenceId = sale.CustomerId,
                ReferenceType = "Customer",
                CreatedDate = DateTime.UtcNow
            };

            _context.JournalEntryItems.Add(cashDebit);
            _context.JournalEntryItems.Add(salesCredit);
            _context.JournalEntryItems.Add(cogsDebit);
            _context.JournalEntryItems.Add(inventoryCredit);

            // If partial payment was received
            if (sale.PaidAmount > 0 && sale.PaidAmount < totalAmount)
            {
                var arIncrease = new JournalEntryItem
                {
                    JournalEntryId = journalEntry.JournalEntryId,
                    AccountType = AccountType.AccountsReceivable,
                    Amount = totalAmount - sale.PaidAmount,
                    Description = "Accounts receivable for unpaid portion",
                    ReferenceId = sale.CustomerId,
                    ReferenceType = "Customer",
                    CreatedDate = DateTime.UtcNow
                };

                _context.JournalEntryItems.Add(arIncrease);
            }

            await _context.SaveChangesAsync();
        }

        private decimal CalculateCostOfGoodsSold(SaleTransaction sale)
        {
            // Simplified COGS calculation - in a real system this would use actual cost tracking
            // For now, we'll use 70% of selling price as cost (30% margin)
            var totalRevenue = sale.TransactionItems.Sum(ti => ti.Quantity * ti.UnitPrice);
            return totalRevenue * 0.7m;
        }

        private async Task UpdateCustomerBalanceAsync(int customerId, decimal totalAmount, decimal paidAmount)
        {
            var customer = await _context.Customers.FindAsync(customerId);
            if (customer != null)
            {
                // Update purchase amount
                customer.TotalPurchaseAmount += totalAmount;
                
                // Calculate outstanding amount (what customer owes)
                decimal outstanding = totalAmount - paidAmount;
                
                if (outstanding > 0)
                {
                    // Customer owes money (credit sale)
                    customer.TotalDueAmount += outstanding;
                }
                else if (paidAmount > totalAmount)
                {
                    // Customer paid more than the sale amount (advance payment)
                    customer.TotalAdvanceAmount += (paidAmount - totalAmount);
                }
                
                await _context.SaveChangesAsync();
            }
        }

        private async Task UpdateVendorBalanceAsync(int vendorId, decimal totalAmount, decimal paidAmount)
        {
            var vendor = await _context.Vendors.FindAsync(vendorId);
            if (vendor != null)
            {
                // Calculate outstanding amount (what company owes vendor)
                decimal outstanding = totalAmount - paidAmount;
                
                if (outstanding > 0)
                {
                    // Company owes money to vendor (credit purchase)
                    vendor.TotalDueAmount += outstanding;
                }
                else if (paidAmount > totalAmount)
                {
                    // Company paid more than the purchase amount (advance payment to vendor)
                    vendor.TotalAdvanceAmount += (paidAmount - totalAmount);
                }
                
                await _context.SaveChangesAsync();
            }
        }

        public async Task<SaleViewModel> UpdateSaleAsync(SaleViewModel saleVm)
        {
            var sale = await _context.SaleTransactions
                .Include(s => s.TransactionItems)
                .FirstOrDefaultAsync(s => s.SaleId == saleVm.SaleId);
            if (sale == null)
                throw new InvalidOperationException("Sale not found");

            _mapper.Map(saleVm, sale);
            await _context.SaveChangesAsync();
            
            return _mapper.Map<SaleViewModel>(sale);
        }

        public async Task<bool> DeleteSaleAsync(int id)
        {
            var sale = await _context.SaleTransactions.FindAsync(id);
            if (sale == null) return false;

            _context.SaleTransactions.Remove(sale);
            await _context.SaveChangesAsync();
            return true;
        }

        // Method to create loose sack from regular inventory
        public async Task CreateLooseSackAsync(int productId, int warehouseId, SackType sackType)
        {
            // Get the actual product entity to check inventory
            var product = await _context.Products.FindAsync(productId);
            if (product == null)
                throw new InvalidOperationException("Product not found");
                
            // Get inventory for this product and warehouse
            var inventory = await _context.Inventories
                .FirstOrDefaultAsync(i => i.ProductId == productId && i.WarehouseId == warehouseId);
            
            if (inventory == null)
                throw new InvalidOperationException($"No inventory found for product {productId} in warehouse {warehouseId}");
                
            var sackWeight = (int)sackType;

            if (inventory.QuantityInKg < sackWeight)
            {
                throw new InvalidOperationException($"Insufficient inventory to create {sackType} sack. Available: {inventory.QuantityInKg}kg, Required: {sackWeight}kg");
            }

            // Create loose sack
            var looseSack = new LooseSack
            {
                ProductId = productId,
                WarehouseId = warehouseId,
                OriginalSackId = 0, // Will be set when we implement sack tracking
                OriginalSackType = sackType,
                CurrentLooseKg = sackWeight,
                OriginalSackWeightKg = sackWeight,
                InitialLooseKg = sackWeight, // Track initial amount
                SoldKg = 0, // No sales yet
                TimesSold = 0, // Never sold
                Status = LooseSackStatus.Active,
                CreatedDate = DateTime.UtcNow
            };

            _context.LooseSacks.Add(looseSack);
            await _context.SaveChangesAsync();

            // Reduce inventory in the Inventory table
            inventory.QuantityInKg -= sackWeight;
            inventory.QuantityInSacks25 = inventory.QuantityInKg / 25; // Standard conversion
            inventory.QuantityInSacks50 = inventory.QuantityInKg / 50; // Standard conversion
            inventory.QuantityInTons = inventory.QuantityInKg / 1000; // Standard conversion
            
            await _context.SaveChangesAsync();
        }

        // Method to manually open a sack for KG sales
        public async Task OpenSackForSaleAsync(int productId, int warehouseId, SackType sackType, decimal kgToOpen)
        {
            // Check if there's already an active loose sack for this product in this warehouse
            var existingLooseSack = await _context.LooseSacks
                .Where(ls => ls.ProductId == productId && 
                           ls.WarehouseId == warehouseId &&
                           ls.Status == LooseSackStatus.Active)
                .FirstOrDefaultAsync();

            if (existingLooseSack != null)
            {
                throw new InvalidOperationException("There's already an active loose sack for this product in this warehouse. Please consume the existing loose sack first.");
            }

            // Check if there's enough inventory in regular sacks
            var inventory = await _context.Inventories
                .FirstOrDefaultAsync(i => i.ProductId == productId && i.WarehouseId == warehouseId);

            if (inventory == null)
            {
                throw new InvalidOperationException("No inventory found for this product in the specified warehouse");
            }

            decimal availableKg = 0;
            switch (sackType)
            {
                case SackType.Sack25:
                    availableKg = inventory.QuantityInSacks25 * 25;
                    break;
                case SackType.Sack50:
                    availableKg = inventory.QuantityInSacks50 * 50;
                    break;
            }

            if (availableKg < kgToOpen)
            {
                throw new InvalidOperationException($"Insufficient inventory to open {kgToOpen}kg. Available: {availableKg}kg");
            }

            // Create new loose sack
            var looseSack = new LooseSack
            {
                ProductId = productId,
                WarehouseId = warehouseId,
                OriginalSackType = sackType,
                OriginalSackWeightKg = sackType == SackType.Sack25 ? 25 : 50,
                CurrentLooseKg = kgToOpen,
                InitialLooseKg = kgToOpen,
                Status = LooseSackStatus.Active,
                CreatedDate = DateTime.UtcNow,
                SoldKg = 0,
                TimesSold = 0
            };

            _context.LooseSacks.Add(looseSack);

            // Update regular inventory (reduce sack count, increase loose kg)
            switch (sackType)
            {
                case SackType.Sack25:
                    inventory.QuantityInSacks25 -= kgToOpen / 25;
                    break;
                case SackType.Sack50:
                    inventory.QuantityInSacks50 -= kgToOpen / 50;
                    break;
            }
            
            inventory.QuantityInKg += kgToOpen; // This represents the loose kg now available

            await _context.SaveChangesAsync();
        }
    }
}
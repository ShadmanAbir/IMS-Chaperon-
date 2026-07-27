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
        private readonly InventoryService _inventoryService;

        public TransactionService(ApplicationDbContext context, IMapper mapper, InventoryService inventoryService)
        {
            _context = context;
            _mapper = mapper;
            _inventoryService = inventoryService;
        }

        // Purchase Methods
        public async Task<IEnumerable<PurchaseViewModel>> GetAllPurchasesAsync()
        {
            var purchases = await _context.PurchaseTransactions
                .Include(p => p.Vendor)
                .Include(p => p.TransactionItems)
                    .ThenInclude(ti => ti.ProductVariant)
                        .ThenInclude(v => v.Product)
                .Include(p => p.TransactionItems)
                    .ThenInclude(ti => ti.Batch)
                .Include(p => p.TransactionItems)
                    .ThenInclude(ti => ti.Warehouse)
                .ToListAsync();
            return _mapper.Map<IEnumerable<PurchaseViewModel>>(purchases);
        }

        public async Task<PurchaseViewModel?> GetPurchaseByIdAsync(int id)
        {
            var purchase = await _context.PurchaseTransactions
                .Include(p => p.Vendor)
                .Include(p => p.TransactionItems)
                    .ThenInclude(ti => ti.ProductVariant)
                        .ThenInclude(v => v.Product)
                .Include(p => p.TransactionItems)
                    .ThenInclude(ti => ti.Batch)
                .Include(p => p.TransactionItems)
                    .ThenInclude(ti => ti.Warehouse)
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

                // Build transaction items and their batches from the view model lines
                purchase.TransactionItems.Clear();
                foreach (var itemVm in purchaseVm.PurchaseItems)
                {
                    if (itemVm.WarehouseId <= 0)
                        throw new InvalidOperationException("Warehouse must be selected for each purchase item");
                    if (itemVm.Quantity <= 0)
                        throw new InvalidOperationException("Quantity must be greater than zero");

                    var batch = await GetOrCreateBatchAsync(itemVm.ProductVariantId,
                        string.IsNullOrWhiteSpace(itemVm.BatchNumber) ? purchase.PurchaseCode : itemVm.BatchNumber.Trim(),
                        itemVm.ExpiryDate, itemVm.ManufactureDate);

                    purchase.TransactionItems.Add(new TransactionItem
                    {
                        TransactionType = "Purchase",
                        ProductVariantId = itemVm.ProductVariantId,
                        Batch = batch,
                        WarehouseId = itemVm.WarehouseId,
                        Quantity = itemVm.Quantity,
                        UnitPrice = itemVm.UnitPrice,
                        CreatedDate = DateTime.UtcNow
                    });
                }

                _context.PurchaseTransactions.Add(purchase);
                await _context.SaveChangesAsync();

                // Link items to the purchase id and move stock in
                foreach (var item in purchase.TransactionItems)
                {
                    item.TransactionId = purchase.PurchaseId;

                    await _inventoryService.AddStockAsync(item.ProductVariantId, item.WarehouseId, item.BatchId!.Value, item.Quantity);

                    _context.InventoryTransactions.Add(new InventoryTransaction
                    {
                        ProductVariantId = item.ProductVariantId,
                        BatchId = item.BatchId,
                        WarehouseId = item.WarehouseId,
                        Type = TransactionType.In,
                        Quantity = item.Quantity,
                        Description = $"Purchase: {purchase.PurchaseCode}",
                        TransactionDate = DateTime.UtcNow,
                        PurchaseTransactionId = purchase.PurchaseId,
                        CreatedDate = DateTime.UtcNow
                    });
                }
                await _context.SaveChangesAsync();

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

        // Finds an existing batch of the variant by number or creates a new one
        private async Task<Batch> GetOrCreateBatchAsync(int productVariantId, string batchNumber,
            DateTime? expiryDate, DateTime? manufactureDate)
        {
            var batch = await _context.Batches
                .FirstOrDefaultAsync(b => b.ProductVariantId == productVariantId && b.BatchNumber == batchNumber);

            if (batch == null)
            {
                batch = new Batch
                {
                    ProductVariantId = productVariantId,
                    BatchNumber = batchNumber,
                    ExpiryDate = expiryDate,
                    ManufactureDate = manufactureDate,
                    IsActive = true,
                    CreatedDate = DateTime.UtcNow
                };
                _context.Batches.Add(batch);
            }
            else
            {
                // Fill in dates if the batch was created without them
                batch.ExpiryDate ??= expiryDate;
                batch.ManufactureDate ??= manufactureDate;
                batch.IsActive = true;
            }

            return batch;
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
                    .ThenInclude(ti => ti.ProductVariant)
                        .ThenInclude(v => v.Product)
                .Include(s => s.TransactionItems)
                    .ThenInclude(ti => ti.Batch)
                .Include(s => s.TransactionItems)
                    .ThenInclude(ti => ti.Warehouse)
                .ToListAsync();
            return _mapper.Map<IEnumerable<SaleViewModel>>(sales);
        }

        public async Task<SaleViewModel?> GetSaleByIdAsync(int id)
        {
            var sale = await _context.SaleTransactions
                .Include(s => s.Customer)
                .Include(s => s.TransactionItems)
                    .ThenInclude(ti => ti.ProductVariant)
                        .ThenInclude(v => v.Product)
                .Include(s => s.TransactionItems)
                    .ThenInclude(ti => ti.Batch)
                .Include(s => s.TransactionItems)
                    .ThenInclude(ti => ti.Warehouse)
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

                _context.SaleTransactions.Add(sale);
                await _context.SaveChangesAsync();

                // Allocate stock per line: FEFO by default, explicit batch when overridden
                foreach (var itemVm in saleVm.SaleItems)
                {
                    if (itemVm.WarehouseId <= 0)
                        throw new InvalidOperationException("Warehouse must be selected for each sale item");
                    if (itemVm.Quantity <= 0)
                        throw new InvalidOperationException("Quantity must be greater than zero");

                    var (success, error, allocations) = await _inventoryService.AllocateFefoAsync(
                        itemVm.ProductVariantId, itemVm.WarehouseId, itemVm.Quantity, itemVm.BatchId);

                    if (!success)
                        throw new InvalidOperationException(error);

                    foreach (var allocation in allocations)
                    {
                        var removeResult = await _inventoryService.RemoveStockAsync(
                            itemVm.ProductVariantId, itemVm.WarehouseId, allocation.BatchId, allocation.Quantity);
                        if (!removeResult.IsSuccess)
                            throw new InvalidOperationException(removeResult.ErrorMessage);

                        _context.InventoryTransactions.Add(new InventoryTransaction
                        {
                            ProductVariantId = itemVm.ProductVariantId,
                            BatchId = allocation.BatchId,
                            WarehouseId = itemVm.WarehouseId,
                            Type = TransactionType.Out,
                            Quantity = allocation.Quantity,
                            Description = $"Sale: {sale.SaleCode} (batch {allocation.BatchNumber})",
                            TransactionDate = DateTime.UtcNow,
                            SaleTransactionId = sale.SaleId,
                            CreatedDate = DateTime.UtcNow
                        });
                    }

                    sale.TransactionItems.Add(new TransactionItem
                    {
                        TransactionId = sale.SaleId,
                        TransactionType = "Sale",
                        ProductVariantId = itemVm.ProductVariantId,
                        // Single-batch line keeps the batch reference; multi-batch split is logged in inventory transactions
                        BatchId = allocations.Count == 1 ? allocations[0].BatchId : itemVm.BatchId,
                        WarehouseId = itemVm.WarehouseId,
                        Quantity = itemVm.Quantity,
                        UnitPrice = itemVm.UnitPrice,
                        CreatedDate = DateTime.UtcNow
                    });
                }

                await _context.SaveChangesAsync();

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

            // Debit: Cash/Bank (asset) when fully paid, otherwise Accounts Receivable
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

            var cogsAmount = await CalculateCostOfGoodsSoldAsync(sale);

            // Debit: Cost of Goods Sold (increase expense)
            var cogsDebit = new JournalEntryItem
            {
                JournalEntryId = journalEntry.JournalEntryId,
                AccountType = AccountType.CostOfGoodsSold,
                Amount = cogsAmount,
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
                Amount = -cogsAmount, // Negative for credit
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

        // COGS from the variants' purchase prices
        private async Task<decimal> CalculateCostOfGoodsSoldAsync(SaleTransaction sale)
        {
            var variantIds = sale.TransactionItems.Select(ti => ti.ProductVariantId).Distinct().ToList();
            var purchasePrices = await _context.ProductVariants
                .Where(v => variantIds.Contains(v.ProductVariantId))
                .ToDictionaryAsync(v => v.ProductVariantId, v => v.PurchasePrice);

            return sale.TransactionItems.Sum(ti =>
                ti.Quantity * (purchasePrices.TryGetValue(ti.ProductVariantId, out var price) ? price : 0));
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
    }
}

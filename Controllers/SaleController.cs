using IMS.Data;
using IMS.Services;
using IMS.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IMS.Controllers
{
    public class SaleController : Controller
    {
        private readonly TransactionService _transactionService;
        private readonly GenericService _genericService;
        private readonly ProductService _productService;
        private readonly InventoryService _inventoryService;
        private readonly ApplicationDbContext _context;

        public SaleController(TransactionService transactionService, GenericService genericService,
            ProductService productService, InventoryService inventoryService, ApplicationDbContext context)
        {
            _transactionService = transactionService;
            _genericService = genericService;
            _productService = productService;
            _inventoryService = inventoryService;
            _context = context;
        }

        // GET: Sale
        public async Task<IActionResult> Index()
        {
            var sales = await _transactionService.GetAllSalesAsync();
            return View(sales);
        }

        // GET: Sale/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var sale = await _transactionService.GetSaleByIdAsync(id);
            if (sale == null)
            {
                return NotFound();
            }
            return View(sale);
        }

        // GET: Sale/Create
        public async Task<IActionResult> Create()
        {
            await LoadDropdownsAsync();
            return View(new SaleViewModel { SaleDate = DateTime.Now, Status = SaleStatus.Completed });
        }

        // POST: Sale/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(SaleViewModel saleVm)
        {
            if (!saleVm.SaleItems.Any(i => i.Quantity > 0))
            {
                ModelState.AddModelError("", "Add at least one sale line.");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    await _transactionService.CreateSaleAsync(saleVm);
                    TempData["SuccessMessage"] = "Sale created successfully! Stock allocated (earliest expiry first).";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"Error creating sale: {ex.Message}");
                }
            }

            await LoadDropdownsAsync();
            return View(saleVm);
        }

        // GET: Sale/CreateWithCustomer/5
        [HttpGet]
        public async Task<IActionResult> CreateWithCustomer(int customerId)
        {
            var customer = await _genericService.GetCustomerByIdAsync(customerId);
            if (customer == null)
            {
                return NotFound();
            }

            var customerBalance = await _genericService.GetCustomerTotalBalanceAsync(customerId);

            ViewBag.Customer = customer;
            ViewBag.CustomerBalance = customerBalance;
            await LoadDropdownsAsync();

            var saleVm = new SaleViewModel
            {
                CustomerId = customerId,
                CustomerName = customer.Name,
                CustomerTotalDueAmount = customer.TotalDueAmount,
                CustomerTotalAdvanceAmount = customer.TotalAdvanceAmount,
                CustomerCurrentBalance = customerBalance,
                SaleDate = DateTime.Now,
                Status = SaleStatus.Completed
            };

            return View("Create", saleVm);
        }

        // GET: Sale/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var sale = await _transactionService.GetSaleByIdAsync(id);
            if (sale == null)
            {
                return NotFound();
            }

            await LoadDropdownsAsync();
            return View(sale);
        }

        // POST: Sale/Edit/5 (header/payment only; lines are immutable once stock moved)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, SaleViewModel saleVm)
        {
            if (id != saleVm.SaleId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    await _transactionService.UpdateSaleAsync(saleVm);
                    TempData["SuccessMessage"] = "Sale updated successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"Error updating sale: {ex.Message}");
                }
            }

            await LoadDropdownsAsync();
            return View(saleVm);
        }

        // GET: Sale/Delete/5
        public async Task<IActionResult> Delete(int id)
        {
            var sale = await _transactionService.GetSaleByIdAsync(id);
            if (sale == null)
            {
                return NotFound();
            }
            return View(sale);
        }

        // POST: Sale/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                await _transactionService.DeleteSaleAsync(id);
                TempData["SuccessMessage"] = "Sale deleted successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error deleting sale: {ex.Message}";
                return RedirectToAction(nameof(Index));
            }
        }

        // GET: Sale/PrintReceipt/5
        public async Task<IActionResult> PrintReceipt(int id)
        {
            var sale = await _transactionService.GetSaleByIdAsync(id);
            if (sale == null)
            {
                return NotFound();
            }

            // Mark receipt as printed
            var saleEntity = await _context.SaleTransactions.FindAsync(id);
            if (saleEntity != null)
            {
                saleEntity.ReceiptPrinted = true;
                saleEntity.ReceiptPrintedDate = DateTime.UtcNow;
                await _context.SaveChangesAsync();
            }

            return RedirectToAction("Sale", "Receipt", new { id = id });
        }

        // AJAX: variant search for line dropdowns
        [HttpGet]
        public async Task<IActionResult> SearchVariants(string? term)
        {
            var variants = await _productService.SearchVariantsAsync(term);
            return Json(variants.Select(v => new
            {
                id = v.ProductVariantId,
                text = $"{v.ProductName} - {v.VariantName} ({v.Sku})",
                sellingPrice = v.SellingPrice,
                purchasePrice = v.PurchasePrice,
                stock = v.TotalStock
            }));
        }

        // AJAX: FEFO-ordered batches of a variant in a warehouse (for the override dropdown)
        [HttpGet]
        public async Task<IActionResult> GetBatches(int variantId, int warehouseId)
        {
            try
            {
                var stock = await _inventoryService.GetAvailableStockAsync(variantId, warehouseId);
                return Json(new
                {
                    success = true,
                    data = stock
                        .OrderBy(s => s.ExpiryDate == null)
                        .ThenBy(s => s.ExpiryDate)
                        .Select(s => new
                        {
                            batchId = s.BatchId,
                            batchNumber = s.BatchNumber,
                            expiryDate = s.ExpiryDate?.ToString("yyyy-MM-dd"),
                            quantity = s.Quantity,
                            isExpired = s.IsExpired
                        })
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // AJAX: batch-level stock of a variant across warehouses (for the stock popup)
        [HttpGet]
        public async Task<IActionResult> GetVariantStock(int variantId)
        {
            try
            {
                var stock = await _inventoryService.GetAvailableStockAsync(variantId);
                return Json(new
                {
                    success = true,
                    data = stock.Select(s => new
                    {
                        s.WarehouseName,
                        s.WarehouseId,
                        s.BatchNumber,
                        expiryDate = s.ExpiryDate?.ToString("yyyy-MM-dd"),
                        s.Quantity
                    })
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // AJAX: look up a variant by its barcode or SKU (scanner support)
        [HttpGet]
        public async Task<IActionResult> ScanBarcode(string code)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(code))
                {
                    return Json(new { success = false, message = "No barcode scanned" });
                }

                var variant = await _productService.GetVariantByBarcodeAsync(code.Trim());
                if (variant == null)
                {
                    return Json(new { success = false, message = "No variant matches this barcode" });
                }

                return Json(new
                {
                    success = true,
                    data = new
                    {
                        id = variant.ProductVariantId,
                        text = $"{variant.ProductName} - {variant.VariantName} ({variant.Sku})",
                        sellingPrice = variant.SellingPrice,
                        purchasePrice = variant.PurchasePrice,
                        stock = variant.TotalStock
                    }
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // GET: Sale/SearchCustomers
        [HttpGet]
        public async Task<IActionResult> SearchCustomers(string term)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(term))
                {
                    var allCustomers = await _genericService.GetAllCustomersAsync();
                    var customerList = allCustomers.Select(c => new
                    {
                        id = c.CustomerId,
                        text = $"{c.Name} ({c.PhoneNumber ?? "No Phone"})"
                    });
                    return Json(new { success = true, data = customerList });
                }

                var customers = await _context.Customers
                    .Where(c => c.Name.Contains(term) ||
                               (c.PhoneNumber != null && c.PhoneNumber.Contains(term)))
                    .Select(c => new
                    {
                        id = c.CustomerId,
                        text = $"{c.Name} ({c.PhoneNumber ?? "No Phone"})"
                    })
                    .ToListAsync();

                return Json(new { success = true, data = customers });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        private async Task LoadDropdownsAsync()
        {
            ViewBag.Customers = await _genericService.GetAllCustomersAsync();
            ViewBag.Warehouses = await _genericService.GetAllWarehousesAsync();
        }
    }
}

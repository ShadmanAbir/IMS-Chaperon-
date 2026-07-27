using IMS.Services;
using IMS.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace IMS.Controllers
{
    public class PurchaseController : Controller
    {
        private readonly TransactionService _transactionService;
        private readonly GenericService _genericService;
        private readonly ProductService _productService;
        private readonly InventoryService _inventoryService;

        public PurchaseController(TransactionService transactionService, GenericService genericService,
            ProductService productService, InventoryService inventoryService)
        {
            _transactionService = transactionService;
            _genericService = genericService;
            _productService = productService;
            _inventoryService = inventoryService;
        }

        // GET: Purchase
        public async Task<IActionResult> Index()
        {
            var purchases = await _transactionService.GetAllPurchasesAsync();
            return View(purchases);
        }

        // GET: Purchase/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var purchase = await _transactionService.GetPurchaseByIdAsync(id);
            if (purchase == null)
            {
                return NotFound();
            }
            return View(purchase);
        }

        // GET: Purchase/Create
        public async Task<IActionResult> Create()
        {
            await LoadDropdownsAsync();
            return View(new PurchaseViewModel { PurchaseDate = DateTime.Now, Status = PurchaseStatus.Completed });
        }

        // POST: Purchase/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(PurchaseViewModel purchaseVm)
        {
            if (!purchaseVm.PurchaseItems.Any(i => i.Quantity > 0))
            {
                ModelState.AddModelError("", "Add at least one purchase line.");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    await _transactionService.CreatePurchaseAsync(purchaseVm);
                    TempData["SuccessMessage"] = "Purchase created successfully! Stock and batches updated.";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"Error creating purchase: {ex.Message}");
                }
            }

            await LoadDropdownsAsync();
            return View(purchaseVm);
        }

        // GET: Purchase/CreateWithVendor/5
        [HttpGet]
        public async Task<IActionResult> CreateWithVendor(int vendorId)
        {
            var vendor = await _genericService.GetVendorByIdAsync(vendorId);
            if (vendor == null)
            {
                return NotFound();
            }

            var vendorBalance = await _genericService.GetVendorTotalBalanceAsync(vendorId);
            await LoadDropdownsAsync();

            var purchaseVm = new PurchaseViewModel
            {
                VendorId = vendorId,
                VendorName = vendor.Name,
                VendorTotalDueAmount = vendor.TotalDueAmount,
                VendorTotalAdvanceAmount = vendor.TotalAdvanceAmount,
                VendorCurrentBalance = vendorBalance,
                PurchaseDate = DateTime.Now,
                Status = PurchaseStatus.Completed
            };

            return View("Create", purchaseVm);
        }

        // GET: Purchase/Edit/5 — header fields only; lines are immutable once stock moved
        public async Task<IActionResult> Edit(int id)
        {
            var purchase = await _transactionService.GetPurchaseByIdAsync(id);
            if (purchase == null)
            {
                return NotFound();
            }

            await LoadDropdownsAsync();
            return View(purchase);
        }

        // POST: Purchase/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, PurchaseViewModel purchaseVm)
        {
            if (id != purchaseVm.PurchaseId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    await _transactionService.UpdatePurchaseAsync(purchaseVm);
                    TempData["SuccessMessage"] = "Purchase updated successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"Error updating purchase: {ex.Message}");
                }
            }

            await LoadDropdownsAsync();
            return View(purchaseVm);
        }

        // GET: Purchase/Delete/5
        public async Task<IActionResult> Delete(int id)
        {
            var purchase = await _transactionService.GetPurchaseByIdAsync(id);
            if (purchase == null)
            {
                return NotFound();
            }
            return View(purchase);
        }

        // POST: Purchase/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                await _transactionService.DeletePurchaseAsync(id);
                TempData["SuccessMessage"] = "Purchase deleted successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error deleting purchase: {ex.Message}";
                return RedirectToAction(nameof(Index));
            }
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
                purchasePrice = v.PurchasePrice,
                stock = v.TotalStock
            }));
        }

        // AJAX: batch-level stock of a variant (for the stock popup)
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

        // GET: Purchase/SearchVendors
        [HttpGet]
        public async Task<IActionResult> SearchVendors(string term)
        {
            try
            {
                var vendors = await _genericService.SearchVendorsAsync(term);
                var vendorList = vendors.Select(v => new {
                    id = v.VendorId,
                    text = $"{v.Name} ({v.PhoneNumber ?? "No Phone"})"
                });
                return Json(new { success = true, data = vendorList });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        private async Task LoadDropdownsAsync()
        {
            ViewBag.Vendors = await _genericService.GetAllVendorsAsync();
            ViewBag.Warehouses = await _genericService.GetAllWarehousesAsync();
        }
    }
}

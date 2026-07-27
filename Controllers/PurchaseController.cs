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
        private readonly UnitConversionService _unitConversionService;
        private readonly InventoryService _inventoryService;
        private readonly UtilityService _utilityService;

        public PurchaseController(TransactionService transactionService, GenericService genericService,
            ProductService productService, UnitConversionService unitConversionService, 
            InventoryService inventoryService, UtilityService utilityService)
        {
            _transactionService = transactionService;
            _genericService = genericService;
            _productService = productService;
            _unitConversionService = unitConversionService;
            _inventoryService = inventoryService;
            _utilityService = utilityService;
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
            ViewBag.Vendors = await _genericService.GetAllVendorsAsync();
            ViewBag.Products = await _productService.GetAllProductsAsync();
            ViewBag.Units = await _unitConversionService.GetBuyableUnitsAsync()
                .ContinueWith(task => task.Result.Where(u => u.UnitName == "25kg Sack" || u.UnitName == "50kg Sack").ToList());
            ViewBag.Warehouses = await _genericService.GetAllWarehousesAsync();
            return View();
        }

        // POST: Purchase/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(PurchaseViewModel purchaseVm)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var createdPurchase = await _transactionService.CreatePurchaseAsync(purchaseVm);
                    
                    // Generate barcodes for each purchase item
                    foreach (var item in purchaseVm.PurchaseItems)
                    {
                        // Generate (productcode+lot) barcode and QR code
                        await GenerateItemBarcodesAsync(item, purchaseVm);
                    }
                    
                    TempData["SuccessMessage"] = "Purchase created successfully with barcodes generated!";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"Error creating purchase: {ex.Message}");
                }
            }
            
            ViewBag.Vendors = await _genericService.GetAllVendorsAsync();
            ViewBag.Products = await _productService.GetAllProductsAsync();
            ViewBag.Units = await _unitConversionService.GetBuyableUnitsAsync()
                .ContinueWith(task => task.Result.Where(u => u.UnitName == "25kg Sack" || u.UnitName == "50kg Sack").ToList());
            ViewBag.Warehouses = await _genericService.GetAllWarehousesAsync();
            return View(purchaseVm);
        }

        // GET: Purchase/Create/WithVendor/5
        [HttpGet]
        public async Task<IActionResult> CreateWithVendor(int vendorId)
        {
            var vendor = await _genericService.GetVendorByIdAsync(vendorId);
            if (vendor == null)
            {
                return NotFound();
            }

            // Get vendor balance information
            var vendorBalance = await _genericService.GetVendorTotalBalanceAsync(vendorId);

            ViewBag.Vendor = vendor;
            ViewBag.VendorBalance = vendorBalance;
            ViewBag.Vendors = await _genericService.GetAllVendorsAsync();
            ViewBag.Products = await _productService.GetAllProductsAsync();
            ViewBag.Units = await _unitConversionService.GetBuyableUnitsAsync()
                .ContinueWith(task => task.Result.Where(u => u.UnitName == "25kg Sack" || u.UnitName == "50kg Sack").ToList());
            ViewBag.Warehouses = await _genericService.GetAllWarehousesAsync();

            var purchaseVm = new PurchaseViewModel
            {
                VendorId = vendorId,
                VendorName = vendor.Name,
                VendorTotalDueAmount = vendor.TotalDueAmount,
                VendorTotalAdvanceAmount = vendor.TotalAdvanceAmount,
                VendorCurrentBalance = vendorBalance,
                PurchaseDate = DateTime.Now
            };

            return View("Create", purchaseVm);
        }

        // New method to generate item-level barcodes after purchase
        private async Task GenerateItemBarcodesAsync(PurchaseItemViewModel item, PurchaseViewModel purchaseVm)
        {
            try
            {
                if (string.IsNullOrEmpty(item.LotNumber) || item.ProductId <= 0)
                    return;

                var product = await _productService.GetProductByIdAsync(item.ProductId);
                if (product == null || string.IsNullOrEmpty(product.ProductCode))
                    return;

                // Generate (productcode+lot) combination
                var combinedCode = $"{product.ProductCode}-{item.LotNumber}";
                
                // Generate barcode
                var barcodeBytes = _utilityService.GenerateBarcode(combinedCode);
                var barcodeFileName = $"barcode_{item.ProductId}_{item.LotNumber}_{purchaseVm.PurchaseId}.png";
                var barcodePath = Path.Combine("wwwroot", "ProductBarcodes", barcodeFileName);
                
                // Ensure directory exists
                var directory = Path.GetDirectoryName(barcodePath);
                if (!Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }
                
                // Save barcode image
                await System.IO.File.WriteAllBytesAsync(barcodePath, barcodeBytes);
                
                // Generate QR code
                var qrCodeBytes = _utilityService.GenerateQRCode(combinedCode);
                var qrCodeFileName = $"qr_{item.ProductId}_{item.LotNumber}_{purchaseVm.PurchaseId}.png";
                var qrCodePath = Path.Combine("wwwroot", "ProductQR", qrCodeFileName);
                
                // Ensure directory exists
                var qrDirectory = Path.GetDirectoryName(qrCodePath);
                if (!Directory.Exists(qrDirectory))
                {
                    Directory.CreateDirectory(qrDirectory);
                }
                
                // Save QR code image
                await System.IO.File.WriteAllBytesAsync(qrCodePath, qrCodeBytes);
                
                // Store the paths in the database (you might want to create a new table for this)
                // For now, we'll just generate the files
            }
            catch (Exception ex)
            {
                // Log the error but don't fail the purchase
                Console.WriteLine($"Error generating barcodes: {ex.Message}");
            }
        }

        // GET: Purchase/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var purchase = await _transactionService.GetPurchaseByIdAsync(id);
            if (purchase == null)
            {
                return NotFound();
            }
            
            ViewBag.Vendors = await _genericService.GetAllVendorsAsync();
            ViewBag.Products = await _productService.GetAllProductsAsync();
            ViewBag.Units = await _unitConversionService.GetBuyableUnitsAsync()
                .ContinueWith(task => task.Result.Where(u => u.UnitName == "25kg Sack" || u.UnitName == "50kg Sack").ToList());
            ViewBag.Warehouses = await _genericService.GetAllWarehousesAsync();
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
            
            ViewBag.Vendors = await _genericService.GetAllVendorsAsync();
            ViewBag.Products = await _productService.GetAllProductsAsync();
            ViewBag.Units = await _unitConversionService.GetBuyableUnitsAsync()
                .ContinueWith(task => task.Result.Where(u => u.UnitName == "25kg Sack" || u.UnitName == "50kg Sack").ToList());
            ViewBag.Warehouses = await _genericService.GetAllWarehousesAsync();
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

        // GET: Purchase/GetStockByProduct
        [HttpGet]
        public async Task<IActionResult> GetStockByProduct(int productId)
        {
            try
            {
                var stockInfo = await _inventoryService.GetAvailableStockByProductAsync(productId);
                return Json(new { success = true, data = stockInfo });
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
    }
}
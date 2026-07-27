using IMS.Data;
using IMS.Models;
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
        private readonly UnitConversionService _unitConversionService;
        private readonly ApplicationDbContext _context;

        public SaleController(TransactionService transactionService, GenericService genericService,
            ProductService productService, UnitConversionService unitConversionService, ApplicationDbContext context)
        {
            _transactionService = transactionService;
            _genericService = genericService;
            _productService = productService;
            _unitConversionService = unitConversionService;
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
            ViewBag.Customers = await _genericService.GetAllCustomersAsync();
            ViewBag.Products = await _productService.GetAllProductsAsync();
            ViewBag.Units = await _unitConversionService.GetSellableUnitsAsync();
            ViewBag.Warehouses = await _genericService.GetAllWarehousesAsync();
            return View();
        }

        // POST: Sale/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(SaleViewModel saleVm)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    await _transactionService.CreateSaleAsync(saleVm);
                    TempData["SuccessMessage"] = "Sale created successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"Error creating sale: {ex.Message}");
                }
            }

            ViewBag.Customers = await _genericService.GetAllCustomersAsync();
            ViewBag.Products = await _productService.GetAllProductsAsync();
            ViewBag.Units = await _unitConversionService.GetSellableUnitsAsync();
            ViewBag.Warehouses = await _genericService.GetAllWarehousesAsync();
            return View(saleVm);
        }

        // GET: Sale/Create/WithCustomer/5
        [HttpGet]
        public async Task<IActionResult> CreateWithCustomer(int customerId)
        {
            var customer = await _genericService.GetCustomerByIdAsync(customerId);
            if (customer == null)
            {
                return NotFound();
            }

            // Get customer balance information
            var customerBalance = await _genericService.GetCustomerTotalBalanceAsync(customerId);

            ViewBag.Customer = customer;
            ViewBag.CustomerBalance = customerBalance;
            ViewBag.Customers = await _genericService.GetAllCustomersAsync();
            ViewBag.Products = await _productService.GetAllProductsAsync();
            ViewBag.Units = await _unitConversionService.GetSellableUnitsAsync();
            ViewBag.Warehouses = await _genericService.GetAllWarehousesAsync();

            var saleVm = new SaleViewModel
            {
                CustomerId = customerId,
                CustomerName = customer.Name,
                CustomerTotalDueAmount = customer.TotalDueAmount,
                CustomerTotalAdvanceAmount = customer.TotalAdvanceAmount,
                CustomerCurrentBalance = customerBalance,
                SaleDate = DateTime.Now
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

            ViewBag.Customers = await _genericService.GetAllCustomersAsync();
            ViewBag.Products = await _productService.GetAllProductsAsync();
            ViewBag.Units = await _unitConversionService.GetSellableUnitsAsync();
            ViewBag.Warehouses = await _genericService.GetAllWarehousesAsync();
            return View(sale);
        }

        // POST: Sale/Edit/5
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

            ViewBag.Customers = await _genericService.GetAllCustomersAsync();
            ViewBag.Products = await _productService.GetAllProductsAsync();
            ViewBag.Units = await _unitConversionService.GetSellableUnitsAsync();
            ViewBag.Warehouses = await _genericService.GetAllWarehousesAsync();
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

        // GET: Sale/CreateLooseSack
        public async Task<IActionResult> CreateLooseSack(int productId, int warehouseId)
        {
            try
            {
                // Get product and inventory information
                var product = await _productService.GetProductByIdAsync(productId);
                if (product == null)
                {
                    TempData["ErrorMessage"] = "Product not found";
                    return RedirectToAction("Index", "Product");
                }

                // Get inventory for this product and warehouse
                var inventory = await _context.Inventories
                    .FirstOrDefaultAsync(i => i.ProductId == productId && i.WarehouseId == warehouseId);

                if (inventory == null)
                {
                    TempData["ErrorMessage"] = "No inventory found for this product in the specified warehouse";
                    return RedirectToAction("Index", "Product");
                }

                // Get warehouse name
                var warehouse = await _context.Warehouses.FindAsync(warehouseId);
                if (warehouse == null)
                {
                    TempData["ErrorMessage"] = "Warehouse not found";
                    return RedirectToAction("Index", "Product");
                }

                var viewModel = new CreateLooseSackViewModel
                {
                    ProductId = productId,
                    Name = product.Name,
                    ProductCode = product.ProductCode,
                    WarehouseId = warehouseId,
                    WarehouseName = warehouse.Name,
                    QuantityInKg = inventory.QuantityInKg,
                    QuantityInSacks25 = inventory.QuantityInSacks25,
                    QuantityInSacks50 = inventory.QuantityInSacks50,
                    QuantityInTons = inventory.QuantityInTons,
                    CreatedDate = product.CreatedDate
                };

                return View(viewModel);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error: {ex.Message}";
                return RedirectToAction("Index", "Product");
            }
        }

        // GET: Sale/OpenSack
        [HttpGet]
        public async Task<IActionResult> OpenSack(int productId, int warehouseId)
        {
            try
            {
                var product = await _productService.GetProductByIdAsync(productId);
                if (product == null)
                {
                    TempData["ErrorMessage"] = "Product not found";
                    return RedirectToAction("Index", "Product");
                }

                var warehouse = await _context.Warehouses.FindAsync(warehouseId);
                if (warehouse == null)
                {
                    TempData["ErrorMessage"] = "Warehouse not found";
                    return RedirectToAction("Index", "Product");
                }

                var inventory = await _context.Inventories
                    .FirstOrDefaultAsync(i => i.ProductId == productId && i.WarehouseId == warehouseId);

                if (inventory == null)
                {
                    TempData["ErrorMessage"] = "No inventory found for this product in the specified warehouse";
                    return RedirectToAction("Index", "Product");
                }

                // Calculate available sacks
                var available25kgSacks = (int)inventory.QuantityInSacks25;
                var available50kgSacks = (int)inventory.QuantityInSacks50;

                ViewBag.Product = product;
                ViewBag.Warehouse = warehouse;
                ViewBag.Available25kgSacks = available25kgSacks;
                ViewBag.Available50kgSacks = available50kgSacks;
                ViewBag.Inventory = inventory;

                return View();
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error: {ex.Message}";
                return RedirectToAction("Index", "Product");
            }
        }

        // POST: Sale/OpenSack
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> OpenSack(int productId, int warehouseId, string sackType, decimal kgToOpen)
        {
            try
            {
                var sackTypeEnum = sackType == "25" ? SackType.Sack25 : SackType.Sack50;
                await _transactionService.OpenSackForSaleAsync(productId, warehouseId, sackTypeEnum, kgToOpen);
                TempData["SuccessMessage"] = "Sack opened successfully!";
                return RedirectToAction("Index", "Product");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error opening sack: {ex.Message}";
                return RedirectToAction("OpenSack", new { productId = productId, warehouseId = warehouseId });
            }
        }

        // GET: Sale/ScanBarcode
        [HttpGet]
        public IActionResult ScanBarcode()
        {
            return View();
        }

        // POST: Sale/ScanBarcode
        [HttpPost]
        public async Task<IActionResult> ScanBarcode(string scannedCode)
        {
            try
            {
                if (string.IsNullOrEmpty(scannedCode))
                {
                    return Json(new { success = false, message = "No barcode scanned" });
                }

                // Parse the scanned code (productcode-lot)
                var parts = scannedCode.Split('-');
                if (parts.Length != 2)
                {
                    return Json(new { success = false, message = "Invalid barcode format" });
                }

                var productCode = parts[0];
                var lotNumber = parts[1];

                // Find product by product code
                var product = await _context.Products
                    .FirstOrDefaultAsync(p => p.ProductCode == productCode);

                if (product == null)
                {
                    return Json(new { success = false, message = "Product not found" });
                }

                // Find inventory with matching lot number
                var inventory = await _context.Inventories
                    .Include(i => i.Warehouse)
                    .FirstOrDefaultAsync(i => i.ProductId == product.ProductId && i.LotNumber == lotNumber);

                if (inventory == null)
                {
                    return Json(new { success = false, message = "No inventory found for this product and lot number" });
                }

                // Get available warehouses for this product
                var warehouses = await _context.Inventories
                    .Where(i => i.ProductId == product.ProductId && i.QuantityInKg > 0)
                    .Include(i => i.Warehouse)
                    .Select(i => new
                    {
                        id = i.WarehouseId,
                        name = i.Warehouse.Name,
                        availableQuantity = i.QuantityInKg
                    })
                    .ToListAsync();

                return Json(new
                {
                    success = true,
                    data = new
                    {
                        productId = product.ProductId,
                        productName = product.Name,
                        productCode = product.ProductCode,
                        lotNumber = lotNumber,
                        currentWarehouseId = inventory.WarehouseId,
                        currentWarehouseName = inventory.Warehouse.Name,
                        availableQuantity = inventory.QuantityInKg,
                        warehouses = warehouses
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

        // GET: Sale/GetProductPrices
        [HttpGet]
        public async Task<IActionResult> GetProductPrices(int productId)
        {
            try
            {
                // Get the latest purchase price for this product
                var latestPurchase = await _context.PurchaseTransactions
                    .Include(p => p.TransactionItems)
                    .Where(p => p.TransactionItems.Any(ti => ti.ProductId == productId))
                    .OrderByDescending(p => p.CreatedDate)
                    .FirstOrDefaultAsync();

                decimal purchasePrice = 0;
                if (latestPurchase != null)
                {
                    var purchaseItem = latestPurchase.TransactionItems
                        .FirstOrDefault(ti => ti.ProductId == productId);
                    if (purchaseItem != null)
                    {
                        purchasePrice = purchaseItem.UnitPrice;
                    }
                }

                // Get suggested price from the SuggestedPrice table
                var suggestedPriceRecord = await _context.Products
                    .Where(sp => sp.ProductId == productId && sp.IsActive)
                    .OrderByDescending(sp => sp.CreatedDate)
                    .FirstOrDefaultAsync();

                decimal suggestedPrice = suggestedPriceRecord?.MarketPrice ?? (purchasePrice * 1.2m); // Fallback to 1.2x purchase price

                return Json(new
                {
                    success = true,
                    data = new
                    {
                        purchasePrice = purchasePrice,
                        suggestedPrice = suggestedPrice
                    }
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // GET: Sale/GetAvailableWarehousesForProduct
        [HttpGet]
        public async Task<IActionResult> GetAvailableWarehousesForProduct(int productId)
        {
            try
            {
                var warehouses = await _context.Inventories
                    .Where(i => i.ProductId == productId && i.QuantityInKg > 0)
                    .Include(i => i.Warehouse)
                    .Select(i => new
                    {
                        id = i.WarehouseId,
                        name = i.Warehouse.Name,
                        availableQuantity = i.QuantityInKg
                    })
                    .ToListAsync();

                return Json(new { success = true, data = warehouses });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
    }
}
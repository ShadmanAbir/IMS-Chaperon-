using IMS.Services;
using IMS.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace IMS.Controllers
{
    public class ProductStockController : Controller
    {
        private readonly ProductStockService _productStockService;
        private readonly ProductService _productService;
        private readonly GenericService _genericService;

        public ProductStockController(ProductStockService productStockService, ProductService productService, GenericService genericService)
        {
            _productStockService = productStockService;
            _productService = productService;
            _genericService = genericService;
        }

        // GET: ProductStock
        public async Task<IActionResult> Index()
        {
            var stocks = await _productStockService.GetAllStocksAsync();
            return View(stocks);
        }

        // GET: ProductStock/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var stock = await _productStockService.GetStockByIdAsync(id);
            if (stock == null)
            {
                return NotFound();
            }
            return View(stock);
        }

        // GET: ProductStock/Create
        public async Task<IActionResult> Create()
        {
            ViewBag.Products = await _productService.GetAllProductsAsync();
            ViewBag.Warehouses = await _genericService.GetAllWarehousesAsync();
            return View(new ProductStockViewModel());
        }

        // POST: ProductStock/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ProductStockViewModel stockVm)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    await _productStockService.CreateStockAsync(stockVm);
                    TempData["SuccessMessage"] = "Stock record created successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"Error creating stock record: {ex.Message}");
                }
            }
            
            ViewBag.Products = await _productService.GetAllProductsAsync();
            ViewBag.Warehouses = await _genericService.GetAllWarehousesAsync();
            return View(stockVm);
        }

        // GET: ProductStock/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var stock = await _productStockService.GetStockByIdAsync(id);
            if (stock == null)
            {
                return NotFound();
            }
            
            ViewBag.Products = await _productService.GetAllProductsAsync();
            ViewBag.Warehouses = await _genericService.GetAllWarehousesAsync();
            return View(stock);
        }

        // POST: ProductStock/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ProductStockViewModel stockVm)
        {
            if (id != stockVm.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    await _productStockService.UpdateStockAsync(stockVm);
                    TempData["SuccessMessage"] = "Stock record updated successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"Error updating stock record: {ex.Message}");
                }
            }
            
            ViewBag.Products = await _productService.GetAllProductsAsync();
            ViewBag.Warehouses = await _genericService.GetAllWarehousesAsync();
            return View(stockVm);
        }

        // GET: ProductStock/Delete/5
        public async Task<IActionResult> Delete(int id)
        {
            var stock = await _productStockService.GetStockByIdAsync(id);
            if (stock == null)
            {
                return NotFound();
            }
            return View(stock);
        }

        // POST: ProductStock/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                await _productStockService.DeleteStockAsync(id);
                TempData["SuccessMessage"] = "Stock record deleted successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error deleting stock record: {ex.Message}";
                return RedirectToAction(nameof(Index));
            }
        }

        // GET: ProductStock/Expiring
        public async Task<IActionResult> Expiring(int days = 30)
        {
            var expiringStocks = await _productStockService.GetExpiringStocksAsync(days);
            ViewBag.Days = days;
            return View(expiringStocks);
        }

        // GET: ProductStock/ByProduct/5
        public async Task<IActionResult> ByProduct(int productId)
        {
            var stocks = await _productStockService.GetStocksByProductAsync(productId);
            ViewBag.ProductId = productId;
            return View("Index", stocks);
        }

        // GET: ProductStock/ByWarehouse/5
        public async Task<IActionResult> ByWarehouse(int warehouseId)
        {
            var stocks = await _productStockService.GetStocksByWarehouseAsync(warehouseId);
            ViewBag.WarehouseId = warehouseId;
            return View("Index", stocks);
        }
    }
}
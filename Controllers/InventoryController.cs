using IMS.Services;
using IMS.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace IMS.Controllers
{
    public class InventoryController : Controller
    {
        private readonly InventoryService _inventoryService;
        private readonly ProductService _productService;
        private readonly GenericService _genericService;

        public InventoryController(InventoryService inventoryService, ProductService productService, GenericService genericService)
        {
            _inventoryService = inventoryService;
            _productService = productService;
            _genericService = genericService;
        }

        // GET: Inventory
        public async Task<IActionResult> Index()
        {
            var inventories = await _inventoryService.GetAllInventoriesAsync();
            return View(inventories);
        }

        // GET: Inventory/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var inventory = await _inventoryService.GetInventoryByIdAsync(id);
            if (inventory == null)
            {
                return NotFound();
            }
            return View(inventory);
        }

        // GET: Inventory/Create
        public async Task<IActionResult> Create()
        {
            ViewBag.Products = await _productService.GetAllProductsAsync();
            ViewBag.Warehouses = await _genericService.GetAllWarehousesAsync();
            return View(new InventoryViewModel());
        }

        // POST: Inventory/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(InventoryViewModel inventoryVm)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    await _inventoryService.CreateInventoryAsync(inventoryVm);
                    TempData["SuccessMessage"] = "Inventory record created successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"Error creating inventory: {ex.Message}");
                }
            }
            
            ViewBag.Products = await _productService.GetAllProductsAsync();
            ViewBag.Warehouses = await _genericService.GetAllWarehousesAsync();
            return View(inventoryVm);
        }

        // GET: Inventory/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var inventory = await _inventoryService.GetInventoryByIdAsync(id);
            if (inventory == null)
            {
                return NotFound();
            }
            
            ViewBag.Products = await _productService.GetAllProductsAsync();
            ViewBag.Warehouses = await _genericService.GetAllWarehousesAsync();
            return View(inventory);
        }

        // POST: Inventory/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, InventoryViewModel inventoryVm)
        {
            if (id != inventoryVm.InventoryId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    await _inventoryService.UpdateInventoryAsync(inventoryVm);
                    TempData["SuccessMessage"] = "Inventory updated successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"Error updating inventory: {ex.Message}");
                }
            }
            
            ViewBag.Products = await _productService.GetAllProductsAsync();
            ViewBag.Warehouses = await _genericService.GetAllWarehousesAsync();
            return View(inventoryVm);
        }

        // GET: Inventory/Delete/5
        public async Task<IActionResult> Delete(int id)
        {
            var inventory = await _inventoryService.GetInventoryByIdAsync(id);
            if (inventory == null)
            {
                return NotFound();
            }
            return View(inventory);
        }

        // POST: Inventory/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                await _inventoryService.DeleteInventoryAsync(id);
                TempData["SuccessMessage"] = "Inventory deleted successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error deleting inventory: {ex.Message}";
                return RedirectToAction(nameof(Index));
            }
        }

        // GET: Inventory/ByProduct/5
        public async Task<IActionResult> ByProduct(int productId)
        {
            var inventories = await _inventoryService.GetInventoryByProductAsync(productId);
            ViewBag.ProductId = productId;
            return View("Index", inventories);
        }

        // GET: Inventory/ByWarehouse/5
        public async Task<IActionResult> ByWarehouse(int warehouseId)
        {
            var inventories = await _inventoryService.GetInventoryByWarehouseAsync(warehouseId);
            ViewBag.WarehouseId = warehouseId;
            return View("Index", inventories);
        }
    }
}
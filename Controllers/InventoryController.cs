using IMS.Services;
using Microsoft.AspNetCore.Mvc;

namespace IMS.Controllers
{
    // Read-only stock views; stock changes happen via purchases, sales, repacks and adjustments
    public class InventoryController : Controller
    {
        private readonly InventoryService _inventoryService;
        private readonly GenericService _genericService;

        public InventoryController(InventoryService inventoryService, GenericService genericService)
        {
            _inventoryService = inventoryService;
            _genericService = genericService;
        }

        // GET: Inventory
        public async Task<IActionResult> Index()
        {
            ViewBag.Warehouses = await _genericService.GetAllWarehousesAsync();
            var inventories = await _inventoryService.GetAllInventoriesAsync();
            return View(inventories);
        }

        // GET: Inventory/ByVariant/5
        public async Task<IActionResult> ByVariant(int variantId)
        {
            ViewBag.Warehouses = await _genericService.GetAllWarehousesAsync();
            var inventories = await _inventoryService.GetInventoryByVariantAsync(variantId);
            return View("Index", inventories);
        }

        // GET: Inventory/ByWarehouse/5
        public async Task<IActionResult> ByWarehouse(int warehouseId)
        {
            ViewBag.Warehouses = await _genericService.GetAllWarehousesAsync();
            ViewBag.WarehouseId = warehouseId;
            var inventories = await _inventoryService.GetInventoryByWarehouseAsync(warehouseId);
            return View("Index", inventories);
        }

        // GET: Inventory/Expiring?days=30
        public async Task<IActionResult> Expiring(int days = 30)
        {
            ViewBag.Warehouses = await _genericService.GetAllWarehousesAsync();
            ViewBag.FilterLabel = $"Expiring within {days} days";
            var inventories = await _inventoryService.GetExpiringSoonAsync(days);
            return View("Index", inventories);
        }

        // GET: Inventory/Expired
        public async Task<IActionResult> Expired()
        {
            ViewBag.Warehouses = await _genericService.GetAllWarehousesAsync();
            ViewBag.FilterLabel = "Expired stock";
            var inventories = await _inventoryService.GetExpiredStockAsync();
            return View("Index", inventories);
        }
    }
}

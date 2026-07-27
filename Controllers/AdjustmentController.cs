using IMS.Data;
using IMS.Models;
using IMS.Services;
using IMS.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace IMS.Controllers
{
    public class AdjustmentController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly InventoryService _inventoryService;

        public AdjustmentController(ApplicationDbContext context, InventoryService inventoryService)
        {
            _context = context;
            _inventoryService = inventoryService;
        }

        public async Task<IActionResult> Index()
        {
            var adjustments = await _context.InventoryAdjustments
                .Include(a => a.ProductVariant)
                .ThenInclude(v => v!.Product)
                .Include(a => a.Batch)
                .Include(a => a.Warehouse)
                .OrderByDescending(a => a.AdjustmentDate)
                .ToListAsync();

            return View(adjustments);
        }

        public async Task<IActionResult> Create()
        {
            var viewModel = new AdjustmentViewModel();
            await LoadDropdownsAsync(viewModel);
            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AdjustmentViewModel model)
        {
            if (model.InventoryId == 0)
            {
                ModelState.AddModelError("", "Select a stock row (variant + batch) to adjust.");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var adjustedBy = User.Identity?.Name ?? "System";
                    var result = await _inventoryService.ProcessInventoryAdjustmentAsync(model, adjustedBy);
                    if (result.IsSuccess)
                    {
                        TempData["SuccessMessage"] = "Inventory adjustment processed successfully.";
                        return RedirectToAction(nameof(Index));
                    }

                    ModelState.AddModelError("", result.ErrorMessage ?? "Failed to process adjustment.");
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"Error processing adjustment: {ex.Message}");
                }
            }

            await LoadDropdownsAsync(model);
            return View(model);
        }

        // AJAX: stock rows (variant + batch) in a warehouse
        public async Task<IActionResult> GetInventoryItems(int warehouseId)
        {
            var inventories = await _context.Inventories
                .Include(i => i.ProductVariant)
                .ThenInclude(v => v!.Product)
                .Include(i => i.Batch)
                .Where(i => i.WarehouseId == warehouseId && i.IsActive && !i.IsDeleted && i.Quantity > 0)
                .OrderBy(i => i.ProductVariant!.Product!.Name)
                .Select(i => new
                {
                    i.InventoryId,
                    variantName = i.ProductVariant!.Product!.Name + " - " + i.ProductVariant.VariantName,
                    batchNumber = i.Batch!.BatchNumber,
                    expiryDate = i.Batch.ExpiryDate != null ? i.Batch.ExpiryDate.Value.ToString("yyyy-MM-dd") : null,
                    i.Quantity
                })
                .ToListAsync();

            return Json(inventories);
        }

        // AJAX: details of one stock row
        public async Task<IActionResult> GetInventoryDetails(int inventoryId)
        {
            var inventory = await _context.Inventories
                .Include(i => i.ProductVariant)
                .ThenInclude(v => v!.Product)
                .Include(i => i.Batch)
                .Include(i => i.Warehouse)
                .FirstOrDefaultAsync(i => i.InventoryId == inventoryId);

            if (inventory == null)
            {
                return Json(new { success = false, message = "Inventory not found" });
            }

            return Json(new
            {
                success = true,
                inventory = new
                {
                    inventory.InventoryId,
                    variantName = inventory.ProductVariant!.Product!.Name + " - " + inventory.ProductVariant.VariantName,
                    warehouseName = inventory.Warehouse?.Name,
                    batchNumber = inventory.Batch?.BatchNumber,
                    expiryDate = inventory.Batch?.ExpiryDate?.ToString("yyyy-MM-dd"),
                    inventory.Quantity
                }
            });
        }

        private async Task LoadDropdownsAsync(AdjustmentViewModel model)
        {
            ViewBag.Warehouses = await _context.Warehouses
                .Where(w => w.IsActive && !w.IsDeleted)
                .OrderBy(w => w.Name)
                .ToListAsync();
            model.AdjustmentTypes = Enum.GetValues(typeof(AdjustmentType))
                .Cast<AdjustmentType>()
                .Select(t => new SelectListItem
                {
                    Value = t.ToString(),
                    Text = t.ToString()
                }).ToList();
            model.AdjustmentReasons = Enum.GetValues(typeof(AdjustmentReason))
                .Cast<AdjustmentReason>()
                .Select(r => new SelectListItem
                {
                    Value = r.ToString(),
                    Text = r.ToString().Replace("_", " ")
                }).ToList();
        }
    }
}

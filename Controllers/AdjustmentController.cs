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
                .Include(a => a.Inventory)
                .ThenInclude(i => i.Product)
                .Include(a => a.Inventory)
                .ThenInclude(i => i.Warehouse)
                .Include(a => a.TargetWarehouse)
                .OrderByDescending(a => a.AdjustmentDate)
                .ToListAsync();

            return View(adjustments);
        }

        public async Task<IActionResult> Create()
        {
            var viewModel = new AdjustmentViewModel
            {
                Warehouses = await _context.Warehouses
                    .Where(w => w.IsActive && !w.IsDeleted)
                    .OrderBy(w => w.Name)
                    .ToListAsync(),
                AdjustmentTypes = Enum.GetValues(typeof(AdjustmentType))
                    .Cast<AdjustmentType>()
                    .Select(t => new SelectListItem
                    {
                        Value = t.ToString(),
                        Text = t.ToString()
                    }).ToList(),
                AdjustmentReasons = Enum.GetValues(typeof(AdjustmentReason))
                    .Cast<AdjustmentReason>()
                    .Select(r => new SelectListItem
                    {
                        Value = r.ToString(),
                        Text = r.ToString().Replace("_", " ")
                    }).ToList()
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AdjustmentViewModel model)
        {
            if (!ModelState.IsValid)
            {
                // Reload dropdown data
                model.Warehouses = await _context.Warehouses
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
                return View(model);
            }

            try
            {
                var result = await _inventoryService.ProcessInventoryAdjustmentAsync(model);
                if (result.IsSuccess)
                {
                    TempData["SuccessMessage"] = "Inventory adjustment processed successfully.";
                    return RedirectToAction(nameof(Index));
                }
                else
                {
                    ModelState.AddModelError("", result.ErrorMessage ?? "Failed to process adjustment.");
                }
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", $"Error processing adjustment: {ex.Message}");
            }

            // Reload dropdown data if there's an error
            model.Warehouses = await _context.Warehouses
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

            return View(model);
        }

        public async Task<IActionResult> GetInventoryItems(int warehouseId)
        {
            var inventories = await _context.Inventories
                .Include(i => i.Product)
                .Where(i => i.WarehouseId == warehouseId && i.IsActive && !i.IsDeleted)
                .Select(i => new
                {
                    i.InventoryId,
                    ProductName = i.Product!.Name,
                    i.LotNumber,
                    i.QuantityInKg,
                    i.QuantityInSacks25,
                    i.QuantityInSacks50,
                    i.QuantityInTons,
                    i.LooseSacks
                })
                .ToListAsync();

            return Json(inventories);
        }

        public async Task<IActionResult> GetInventoryDetails(int inventoryId)
        {
            var inventory = await _context.Inventories
                .Include(i => i.Product)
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
                    ProductName = inventory.Product?.Name,
                    WarehouseName = inventory.Warehouse?.Name,
                    inventory.LotNumber,
                    inventory.QuantityInKg,
                    inventory.QuantityInSacks25,
                    inventory.QuantityInSacks50,
                    inventory.QuantityInTons,
                    inventory.LooseSacks
                }
            });
        }
    }
}
using IMS.Services;
using IMS.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace IMS.Controllers
{
    public class WarehouseController : Controller
    {
        private readonly GenericService _genericService;

        public WarehouseController(GenericService genericService)
        {
            _genericService = genericService;
        }

        // GET: Warehouse
        public async Task<IActionResult> Index()
        {
            var warehouses = await _genericService.GetAllWarehousesAsync();
            return View(warehouses);
        }

        // GET: Warehouse/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var warehouse = await _genericService.GetWarehouseByIdAsync(id);
            if (warehouse == null)
            {
                return NotFound();
            }
            return View(warehouse);
        }

        // GET: Warehouse/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Warehouse/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(WarehouseViewModel warehouseVm)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    await _genericService.CreateWarehouseAsync(warehouseVm);
                    TempData["SuccessMessage"] = "Warehouse created successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"Error creating warehouse: {ex.Message}");
                }
            }
            return View(warehouseVm);
        }

        // GET: Warehouse/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var warehouse = await _genericService.GetWarehouseByIdAsync(id);
            if (warehouse == null)
            {
                return NotFound();
            }
            return View(warehouse);
        }

        // POST: Warehouse/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, WarehouseViewModel warehouseVm)
        {
            if (id != warehouseVm.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    await _genericService.UpdateWarehouseAsync(warehouseVm);
                    TempData["SuccessMessage"] = "Warehouse updated successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"Error updating warehouse: {ex.Message}");
                }
            }
            return View(warehouseVm);
        }

        // GET: Warehouse/Delete/5
        public async Task<IActionResult> Delete(int id)
        {
            var warehouse = await _genericService.GetWarehouseByIdAsync(id);
            if (warehouse == null)
            {
                return NotFound();
            }
            return View(warehouse);
        }

        // POST: Warehouse/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                await _genericService.DeleteWarehouseAsync(id);
                TempData["SuccessMessage"] = "Warehouse deleted successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error deleting warehouse: {ex.Message}";
                return RedirectToAction(nameof(Index));
            }
        }
    }
}
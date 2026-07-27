using IMS.Services;
using IMS.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace IMS.Controllers
{
    public class UnitConversionController : Controller
    {
        private readonly UnitConversionService _unitConversionService;

        public UnitConversionController(UnitConversionService unitConversionService)
        {
            _unitConversionService = unitConversionService;
        }

        // GET: UnitConversion
        public async Task<IActionResult> Index()
        {
            var units = await _unitConversionService.GetAllUnitConversionsAsync();
            return View(units);
        }

        // GET: UnitConversion/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var unit = await _unitConversionService.GetUnitConversionByIdAsync(id);
            if (unit == null)
            {
                return NotFound();
            }
            return View(unit);
        }

        // GET: UnitConversion/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: UnitConversion/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(UnitConversionViewModel unitVm)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    await _unitConversionService.CreateUnitConversionAsync(unitVm);
                    TempData["SuccessMessage"] = "Unit conversion created successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"Error creating unit conversion: {ex.Message}");
                }
            }
            return View(unitVm);
        }

        // GET: UnitConversion/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var unit = await _unitConversionService.GetUnitConversionByIdAsync(id);
            if (unit == null)
            {
                return NotFound();
            }
            return View(unit);
        }

        // POST: UnitConversion/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, UnitConversionViewModel unitVm)
        {
            if (id != unitVm.UnitConversionId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    await _unitConversionService.UpdateUnitConversionAsync(unitVm);
                    TempData["SuccessMessage"] = "Unit conversion updated successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"Error updating unit conversion: {ex.Message}");
                }
            }
            return View(unitVm);
        }

        // GET: UnitConversion/Delete/5
        public async Task<IActionResult> Delete(int id)
        {
            var unit = await _unitConversionService.GetUnitConversionByIdAsync(id);
            if (unit == null)
            {
                return NotFound();
            }
            return View(unit);
        }

        // POST: UnitConversion/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                await _unitConversionService.DeleteUnitConversionAsync(id);
                TempData["SuccessMessage"] = "Unit conversion deleted successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error deleting unit conversion: {ex.Message}";
                return RedirectToAction(nameof(Index));
            }
        }

        // GET: UnitConversion/Convert
        public async Task<IActionResult> Convert(decimal quantity, int fromUnitId, int toUnitId)
        {
            try
            {
                var fromKg = await _unitConversionService.ConvertToKgAsync(quantity, fromUnitId);
                var result = await _unitConversionService.ConvertFromKgAsync(fromKg, toUnitId);
                
                return Json(new { success = true, result });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // Unit Demo Actions - Moved from UnitDemoController
        public async Task<IActionResult> Demo()
        {
            // Get all units
            var allUnits = await _unitConversionService.GetAllUnitConversionsAsync();
            ViewBag.AllUnits = allUnits;

            // Get units by context
            // Note: Since UnitManagementService is no longer directly available, 
            // we'll use the UnitConversionService for demo purposes
            ViewBag.AllUnitsList = allUnits;

            return View();
        }

        public async Task<IActionResult> ProductUnits(int productId = 1)
        {
            // This functionality requires UnitManagementService which we consolidated
            // For demo purposes, we'll show all available units
            var units = await _unitConversionService.GetAllUnitConversionsAsync();
            ViewBag.ProductId = productId;
            ViewBag.Units = units;

            return View();
        }

        public async Task<IActionResult> UnitConversionDemo()
        {
            // Demo unit conversion
            var units = await _unitConversionService.GetAllUnitConversionsAsync();
            ViewBag.Units = units.Take(5); // Show first 5 units for demo

            return View();
        }

        [HttpPost]
        public async Task<IActionResult> ConvertUnit(decimal quantity, int fromUnitId, int toUnitId)
        {
            try
            {
                // Using the existing conversion methods
                var fromKg = await _unitConversionService.ConvertToKgAsync(quantity, fromUnitId);
                var result = await _unitConversionService.ConvertFromKgAsync(fromKg, toUnitId);
                
                return Json(new { success = true, result = result });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
    }
}
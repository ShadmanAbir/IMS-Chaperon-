using IMS.Services;
using IMS.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace IMS.Controllers
{
    public class VendorController : Controller
    {
        private readonly GenericService _genericService;

        public VendorController(GenericService genericService)
        {
            _genericService = genericService;
        }

        // GET: Vendor
        public async Task<IActionResult> Index()
        {
            var vendors = await _genericService.GetAllVendorsAsync();
            return View(vendors);
        }

        // GET: Vendor/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var vendor = await _genericService.GetVendorByIdAsync(id);
            if (vendor == null)
            {
                return NotFound();
            }
            
            // Get transaction history
            var transactionHistory = await _genericService.GetVendorTransactionHistoryAsync(id);
            var balance = await _genericService.GetVendorTotalBalanceAsync(id);
            
            // Add transaction history to ViewBag
            ViewBag.TransactionHistory = transactionHistory;
            ViewBag.Balance = balance;
            
            return View(vendor);
        }

        // GET: Vendor/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Vendor/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(VendorViewModel vendorVm)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    await _genericService.CreateVendorAsync(vendorVm);
                    TempData["SuccessMessage"] = "Vendor created successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"Error creating vendor: {ex.Message}");
                }
            }
            return View(vendorVm);
        }

        // GET: Vendor/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var vendor = await _genericService.GetVendorByIdAsync(id);
            if (vendor == null)
            {
                return NotFound();
            }
            return View(vendor);
        }

        // POST: Vendor/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, VendorViewModel vendorVm)
        {
            if (id != vendorVm.VendorId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    await _genericService.UpdateVendorAsync(vendorVm);
                    TempData["SuccessMessage"] = "Vendor updated successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"Error updating vendor: {ex.Message}");
                }
            }
            return View(vendorVm);
        }

        // GET: Vendor/Delete/5
        public async Task<IActionResult> Delete(int id)
        {
            var vendor = await _genericService.GetVendorByIdAsync(id);
            if (vendor == null)
            {
                return NotFound();
            }
            return View(vendor);
        }

        // POST: Vendor/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                await _genericService.DeleteVendorAsync(id);
                TempData["SuccessMessage"] = "Vendor deleted successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error deleting vendor: {ex.Message}";
                return RedirectToAction(nameof(Index));
            }
        }
    }
}
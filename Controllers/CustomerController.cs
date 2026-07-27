using IMS.Services;
using IMS.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace IMS.Controllers
{
    public class CustomerController : Controller
    {
        private readonly GenericService _genericService;

        public CustomerController(GenericService genericService)
        {
            _genericService = genericService;
        }

        // GET: Customer
        public async Task<IActionResult> Index()
        {
            var customers = await _genericService.GetAllCustomersAsync();
            return View(customers);
        }

        // GET: Customer/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var customer = await _genericService.GetCustomerByIdAsync(id);
            if (customer == null)
            {
                return NotFound();
            }
            
            // Get transaction history
            var transactionHistory = await _genericService.GetCustomerTransactionHistoryAsync(id);
            var balance = await _genericService.GetCustomerTotalBalanceAsync(id);
            
            // Add transaction history to ViewBag
            ViewBag.TransactionHistory = transactionHistory;
            ViewBag.Balance = balance;
            
            return View(customer);
        }

        // GET: Customer/Create
        public IActionResult Create()
        {
            return View(new CustomerViewModel());
        }
        
        // POST: Customer/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CustomerViewModel customerVm)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    await _genericService.CreateCustomerAsync(customerVm);
                    TempData["SuccessMessage"] = "Customer created successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"Error creating customer: {ex.Message}");
                }
            }
            return View(customerVm);
        }

        // GET: Customer/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var customer = await _genericService.GetCustomerByIdAsync(id);
            if (customer == null)
            {
                return NotFound();
            }
            return View(customer);
        }

        // POST: Customer/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, CustomerViewModel customerVm)
        {
            if (id != customerVm.CustomerId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    await _genericService.UpdateCustomerAsync(customerVm);
                    TempData["SuccessMessage"] = "Customer updated successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"Error updating customer: {ex.Message}");
                }
            }
            return View(customerVm);
        }

        // GET: Customer/Delete/5
        public async Task<IActionResult> Delete(int id)
        {
            var customer = await _genericService.GetCustomerByIdAsync(id);
            if (customer == null)
            {
                return NotFound();
            }
            return View(customer);
        }

        // POST: Customer/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                await _genericService.DeleteCustomerAsync(id);
                TempData["SuccessMessage"] = "Customer deleted successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error deleting customer: {ex.Message}";
                return RedirectToAction(nameof(Index));
            }
        }
    }
}
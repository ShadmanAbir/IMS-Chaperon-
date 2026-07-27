using IMS.Data;
using Microsoft.AspNetCore.Mvc;

namespace IMS.Controllers
{
    public class SuggestedPriceController : Controller
    {
        private readonly ApplicationDbContext _context;

        public SuggestedPriceController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: SuggestedPrice
        //public async Task<IActionResult> Index()
        //{
        //    //var suggestedPrices = await _context.SuggestedPrices
        //    //    .Include(sp => sp.Product)
        //    //    .Where(sp => sp.IsActive)
        //    //    .OrderBy(sp => sp.Product.Name)
        //    //    .ToListAsync();

        //    var suggestedPrices;
        //    return View(suggestedPrices);
        //}

        // GET: SuggestedPrice/Create
        //public async Task<IActionResult> Create()
        //{
        //    ViewBag.Products = await _context.Products
        //        .Where(p => p.IsActive)
        //        .OrderBy(p => p.Name)
        //        .ToListAsync();
        //    return View();
        //}

        // POST: SuggestedPrice/Create
        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> Create(SuggestedPrice suggestedPrice)
        //{
        //    if (ModelState.IsValid)
        //    {
        //        // Check if there's already an active suggested price for this product
        //        var existingPrice = await _context.SuggestedPrices
        //            .FirstOrDefaultAsync(sp => sp.ProductId == suggestedPrice.ProductId && sp.IsActive);

        //        if (existingPrice != null)
        //        {
        //            // Deactivate the existing price
        //            existingPrice.IsActive = false;
        //        }

        //        suggestedPrice.CreatedDate = DateTime.UtcNow;
        //        _context.SuggestedPrices.Add(suggestedPrice);
        //        await _context.SaveChangesAsync();

        //        TempData["SuccessMessage"] = "Suggested price created successfully!";
        //        return RedirectToAction(nameof(Index));
        //    }

        //    ViewBag.Products = await _context.Products
        //        .Where(p => p.IsActive)
        //        .OrderBy(p => p.Name)
        //        .ToListAsync();
        //    return View(suggestedPrice);
        //}

        // GET: SuggestedPrice/Edit/5
        //public async Task<IActionResult> Edit(int id)
        //{
        //    var suggestedPrice = await _context.SuggestedPrices
        //        .Include(sp => sp.Product)
        //        .FirstOrDefaultAsync(sp => sp.SuggestedPriceId == id);

        //    if (suggestedPrice == null)
        //    {
        //        return NotFound();
        //    }

        //    ViewBag.Products = await _context.Products
        //        .Where(p => p.IsActive)
        //        .OrderBy(p => p.Name)
        //        .ToListAsync();
        //    return View(suggestedPrice);
        //}

        //// POST: SuggestedPrice/Edit/5
        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> Edit(int id, SuggestedPrice suggestedPrice)
        //{
        //    if (id != suggestedPrice.SuggestedPriceId)
        //    {
        //        return NotFound();
        //    }

        //    if (ModelState.IsValid)
        //    {
        //        try
        //        {
        //            var existingPrice = await _context.SuggestedPrices.FindAsync(id);
        //            if (existingPrice == null)
        //            {
        //                return NotFound();
        //            }

        //            // Update properties
        //            existingPrice.ProductId = suggestedPrice.ProductId;
        //            existingPrice.Price = suggestedPrice.Price;
        //            existingPrice.Notes = suggestedPrice.Notes;

        //            await _context.SaveChangesAsync();
        //            TempData["SuccessMessage"] = "Suggested price updated successfully!";
        //            return RedirectToAction(nameof(Index));
        //        }
        //        catch (Exception ex)
        //        {
        //            ModelState.AddModelError("", $"Error updating suggested price: {ex.Message}");
        //        }
        //    }

        //    ViewBag.Products = await _context.Products
        //        .Where(p => p.IsActive)
        //        .OrderBy(p => p.Name)
        //        .ToListAsync();
        //    return View(suggestedPrice);
        //}

        // GET: SuggestedPrice/Delete/5
        //public async Task<IActionResult> Delete(int id)
        //{
        //    var suggestedPrice = await _context.SuggestedPrices
        //        .Include(sp => sp.Product)
        //        .FirstOrDefaultAsync(sp => sp.SuggestedPriceId == id);

        //    if (suggestedPrice == null)
        //    {
        //        return NotFound();
        //    }
        //    return View(suggestedPrice);
        //}

        //// POST: SuggestedPrice/Delete/5
        //[HttpPost, ActionName("Delete")]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> DeleteConfirmed(int id)
        //{
        //    var suggestedPrice = await _context.SuggestedPrices.FindAsync(id);
        //    if (suggestedPrice != null)
        //    {
        //        // Soft delete - set IsActive to false
        //        suggestedPrice.IsActive = false;
        //        await _context.SaveChangesAsync();
        //        TempData["SuccessMessage"] = "Suggested price deleted successfully!";
        //    }
        //    return RedirectToAction(nameof(Index));
        //}

        //// GET: SuggestedPrice/GetByProduct/5
        //[HttpGet]
        //public async Task<IActionResult> GetByProduct(int productId)
        //{
        //    try
        //    {
        //        var suggestedPrice = await _context.SuggestedPrices
        //            .Where(sp => sp.ProductId == productId && sp.IsActive)
        //            .OrderByDescending(sp => sp.CreatedDate)
        //            .FirstOrDefaultAsync();

        //        if (suggestedPrice == null)
        //        {
        //            return Json(new { success = false, message = "No suggested price found for this product" });
        //        }

        //        return Json(new
        //        {
        //            success = true,
        //            data = new
        //            {
        //                price = suggestedPrice.Price,
        //                notes = suggestedPrice.Notes
        //            }
        //        });
        //    }
        //    catch (Exception ex)
        //    {
        //        return Json(new { success = false, message = ex.Message });
        //    }
        //}
    }
}
using IMS.Data;
using IMS.Services;
using IMS.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace IMS.Controllers
{
    public class PackConversionController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly PackConversionService _packConversionService;
        private readonly GenericService _genericService;

        public PackConversionController(ApplicationDbContext context,
            PackConversionService packConversionService, GenericService genericService)
        {
            _context = context;
            _packConversionService = packConversionService;
            _genericService = genericService;
        }

        // GET: PackConversion — rules + repack history
        public async Task<IActionResult> Index()
        {
            ViewBag.History = await _packConversionService.GetRepackHistoryAsync();
            var rules = await _packConversionService.GetAllRulesAsync();
            return View(rules);
        }

        // GET: PackConversion/Create
        public async Task<IActionResult> Create()
        {
            await LoadProductsAsync();
            return View(new PackConversionViewModel());
        }

        // POST: PackConversion/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(PackConversionViewModel vm)
        {
            if (ModelState.IsValid)
            {
                var result = await _packConversionService.CreateRuleAsync(vm);
                if (result.IsSuccess)
                {
                    TempData["SuccessMessage"] = "Conversion rule created.";
                    return RedirectToAction(nameof(Index));
                }
                ModelState.AddModelError("", result.ErrorMessage ?? "Error creating rule.");
            }
            await LoadProductsAsync();
            return View(vm);
        }

        // POST: PackConversion/Delete
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await _packConversionService.DeleteRuleAsync(id);
            TempData[result.IsSuccess ? "SuccessMessage" : "ErrorMessage"] =
                result.IsSuccess ? "Conversion rule deleted." : result.ErrorMessage;
            return RedirectToAction(nameof(Index));
        }

        // GET: PackConversion/Repack
        public async Task<IActionResult> Repack(int? ruleId)
        {
            var vm = new RepackViewModel { PackConversionId = ruleId ?? 0 };
            await LoadRepackDropdownsAsync(vm);
            return View(vm);
        }

        // POST: PackConversion/Repack
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Repack(RepackViewModel vm)
        {
            if (ModelState.IsValid)
            {
                var result = await _packConversionService.ExecuteRepackAsync(vm);
                if (result.IsSuccess)
                {
                    TempData["SuccessMessage"] = "Repack executed successfully.";
                    return RedirectToAction(nameof(Index));
                }
                ModelState.AddModelError("", result.ErrorMessage ?? "Error executing repack.");
            }
            await LoadRepackDropdownsAsync(vm);
            return View(vm);
        }

        // AJAX: variants of a product (for the rule form)
        [HttpGet]
        public async Task<IActionResult> GetVariants(int productId)
        {
            var variants = await _context.ProductVariants
                .Where(v => v.ProductId == productId && v.IsActive && !v.IsDeleted)
                .Select(v => new { id = v.ProductVariantId, name = v.VariantName, sku = v.Sku })
                .ToListAsync();
            return Json(variants);
        }

        // AJAX: rule details incl. source/target names for the chosen direction
        [HttpGet]
        public async Task<IActionResult> GetRuleInfo(int ruleId, bool reverse)
        {
            var rule = await _context.PackConversions
                .Include(pc => pc.FromVariant)
                .Include(pc => pc.ToVariant)
                .FirstOrDefaultAsync(pc => pc.PackConversionId == ruleId);
            if (rule == null) return NotFound();

            var sourceVariant = reverse ? rule.ToVariant : rule.FromVariant;
            var targetVariant = reverse ? rule.FromVariant : rule.ToVariant;
            var sourceQty = reverse ? rule.ToQuantity : rule.FromQuantity;
            var targetQty = reverse ? rule.FromQuantity : rule.ToQuantity;

            return Json(new
            {
                sourceVariantId = sourceVariant.ProductVariantId,
                sourceVariantName = sourceVariant.VariantName,
                targetVariantId = targetVariant.ProductVariantId,
                targetVariantName = targetVariant.VariantName,
                sourceQty,
                targetQty
            });
        }

        // AJAX: source batches with available stock for the rule direction + warehouse
        [HttpGet]
        public async Task<IActionResult> GetSourceBatches(int ruleId, bool reverse, int warehouseId)
        {
            var rule = await _context.PackConversions.FindAsync(ruleId);
            if (rule == null) return NotFound();

            var sourceVariantId = reverse ? rule.ToVariantId : rule.FromVariantId;

            var batches = await _context.Inventories
                .Include(i => i.Batch)
                .Where(i => i.ProductVariantId == sourceVariantId && i.WarehouseId == warehouseId
                            && i.IsActive && i.Quantity > 0)
                .OrderBy(i => i.Batch.ExpiryDate == null)
                .ThenBy(i => i.Batch.ExpiryDate)
                .Select(i => new
                {
                    batchId = i.BatchId,
                    batchNumber = i.Batch.BatchNumber,
                    expiryDate = i.Batch.ExpiryDate,
                    quantity = i.Quantity
                })
                .ToListAsync();

            return Json(batches);
        }

        private async Task LoadProductsAsync()
        {
            var products = await _context.Products
                .Where(p => p.IsActive && !p.IsDeleted)
                .OrderBy(p => p.Name)
                .Select(p => new SelectListItem { Value = p.ProductId.ToString(), Text = p.Name })
                .ToListAsync();
            ViewBag.Products = products;
        }

        private async Task LoadRepackDropdownsAsync(RepackViewModel vm)
        {
            var rules = await _packConversionService.GetAllRulesAsync();
            vm.Rules = rules
                .Where(r => r.IsActive)
                .Select(r => new SelectListItem
                {
                    Value = r.PackConversionId.ToString(),
                    Text = $"{r.ProductName}: {r.RuleText}"
                }).ToList();

            var warehouses = await _genericService.GetAllWarehousesAsync();
            vm.Warehouses = warehouses
                .Select(w => new SelectListItem { Value = w.Id.ToString(), Text = w.Name })
                .ToList();
        }
    }
}

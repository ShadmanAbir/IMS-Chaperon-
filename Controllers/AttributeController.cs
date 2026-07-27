using IMS.Data;
using IMS.Models;
using IMS.ViewModels;
using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IMS.Controllers
{
    // Admin catalog of attributes (Size, Shade, ...) and their values
    public class AttributeController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IMapper _mapper;

        public AttributeController(ApplicationDbContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        // GET: Attribute
        public async Task<IActionResult> Index()
        {
            var attributes = await _context.ProductAttributes
                .Include(a => a.Values)
                .Where(a => !a.IsDeleted)
                .OrderBy(a => a.Name)
                .ToListAsync();

            return View(_mapper.Map<List<AttributeViewModel>>(attributes));
        }

        // POST: Attribute/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                TempData["ErrorMessage"] = "Attribute name is required.";
                return RedirectToAction(nameof(Index));
            }

            name = name.Trim();
            var exists = await _context.ProductAttributes.AnyAsync(a => a.Name == name && !a.IsDeleted);
            if (exists)
            {
                TempData["ErrorMessage"] = $"Attribute '{name}' already exists.";
                return RedirectToAction(nameof(Index));
            }

            _context.ProductAttributes.Add(new ProductAttribute
            {
                Name = name,
                IsActive = true,
                CreatedDate = DateTime.UtcNow
            });
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Attribute '{name}' created.";
            return RedirectToAction(nameof(Index));
        }

        // POST: Attribute/Rename
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Rename(int id, string name)
        {
            var attribute = await _context.ProductAttributes.FindAsync(id);
            if (attribute == null) return NotFound();

            if (string.IsNullOrWhiteSpace(name))
            {
                TempData["ErrorMessage"] = "Attribute name is required.";
                return RedirectToAction(nameof(Index));
            }

            attribute.Name = name.Trim();
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Attribute renamed.";
            return RedirectToAction(nameof(Index));
        }

        // POST: Attribute/Delete
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var attribute = await _context.ProductAttributes
                .Include(a => a.Values).ThenInclude(v => v.VariantAttributeValues)
                .FirstOrDefaultAsync(a => a.ProductAttributeId == id);
            if (attribute == null) return NotFound();

            if (attribute.Values.Any(v => v.VariantAttributeValues.Any()))
            {
                TempData["ErrorMessage"] = "Cannot delete: attribute values are used by product variants.";
                return RedirectToAction(nameof(Index));
            }

            _context.ProductAttributeValues.RemoveRange(attribute.Values);
            _context.ProductAttributes.Remove(attribute);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Attribute deleted.";
            return RedirectToAction(nameof(Index));
        }

        // POST: Attribute/AddValue
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddValue(int attributeId, string value)
        {
            var attribute = await _context.ProductAttributes.FindAsync(attributeId);
            if (attribute == null) return NotFound();

            if (string.IsNullOrWhiteSpace(value))
            {
                TempData["ErrorMessage"] = "Value is required.";
                return RedirectToAction(nameof(Index));
            }

            value = value.Trim();
            var exists = await _context.ProductAttributeValues
                .AnyAsync(v => v.ProductAttributeId == attributeId && v.Value == value && !v.IsDeleted);
            if (exists)
            {
                TempData["ErrorMessage"] = $"Value '{value}' already exists for {attribute.Name}.";
                return RedirectToAction(nameof(Index));
            }

            _context.ProductAttributeValues.Add(new ProductAttributeValue
            {
                ProductAttributeId = attributeId,
                Value = value,
                IsActive = true,
                CreatedDate = DateTime.UtcNow
            });
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Value '{value}' added to {attribute.Name}.";
            return RedirectToAction(nameof(Index));
        }

        // POST: Attribute/DeleteValue
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteValue(int id)
        {
            var value = await _context.ProductAttributeValues
                .Include(v => v.VariantAttributeValues)
                .FirstOrDefaultAsync(v => v.ProductAttributeValueId == id);
            if (value == null) return NotFound();

            if (value.VariantAttributeValues.Any())
            {
                TempData["ErrorMessage"] = "Cannot delete: this value is used by product variants.";
                return RedirectToAction(nameof(Index));
            }

            _context.ProductAttributeValues.Remove(value);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Value deleted.";
            return RedirectToAction(nameof(Index));
        }

        // GET: Attribute/GetAttributesWithValues (AJAX for variant forms)
        [HttpGet]
        public async Task<IActionResult> GetAttributesWithValues()
        {
            var attributes = await _context.ProductAttributes
                .Include(a => a.Values)
                .Where(a => a.IsActive && !a.IsDeleted)
                .OrderBy(a => a.Name)
                .Select(a => new
                {
                    id = a.ProductAttributeId,
                    name = a.Name,
                    values = a.Values
                        .Where(v => v.IsActive && !v.IsDeleted)
                        .Select(v => new { id = v.ProductAttributeValueId, value = v.Value })
                })
                .ToListAsync();

            return Json(attributes);
        }
    }
}

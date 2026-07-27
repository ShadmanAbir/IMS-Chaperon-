using IMS.Data;
using IMS.Services;
using IMS.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IMS.Controllers
{
    public class ProductController : Controller
    {
        private readonly ProductService _productService;
        private readonly UtilityService _utilityService;
        private readonly GenericService _genericService;
        private readonly ApplicationDbContext _context;

        public ProductController(ProductService productService, UtilityService utilityService,
            GenericService genericService, ApplicationDbContext context)
        {
            _productService = productService;
            _utilityService = utilityService;
            _genericService = genericService;
            _context = context;
        }

        // GET: Product
        public async Task<IActionResult> Index()
        {
            var products = await _productService.GetAllProductsAsync();
            return View(products);
        }

        // GET: Product/Details/5 — product info + variants tab
        public async Task<IActionResult> Details(int id)
        {
            var product = await _productService.GetProductByIdAsync(id);
            if (product == null)
            {
                return NotFound();
            }
            return View(product);
        }

        // GET: Product/Create
        public async Task<IActionResult> Create()
        {
            ViewBag.Vendors = await _genericService.GetAllVendorsAsync();
            return View(new ProductViewModel { IsActive = true });
        }

        // POST: Product/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ProductViewModel productVm)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    if (!await TryUploadImageAsync(productVm))
                    {
                        ViewBag.Vendors = await _genericService.GetAllVendorsAsync();
                        return View(productVm);
                    }

                    var created = await _productService.CreateProductAsync(productVm);
                    TempData["SuccessMessage"] = "Product created. Now add its variants.";
                    return RedirectToAction(nameof(Details), new { id = created.ProductId });
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"Error creating product: {ex.Message}");
                }
            }

            ViewBag.Vendors = await _genericService.GetAllVendorsAsync();
            return View(productVm);
        }

        // GET: Product/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var product = await _productService.GetProductByIdAsync(id);
            if (product == null)
            {
                return NotFound();
            }

            ViewBag.Vendors = await _genericService.GetAllVendorsAsync();
            return View(product);
        }

        // POST: Product/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ProductViewModel productVm)
        {
            if (id != productVm.ProductId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    if (!await TryUploadImageAsync(productVm))
                    {
                        ViewBag.Vendors = await _genericService.GetAllVendorsAsync();
                        return View(productVm);
                    }

                    await _productService.UpdateProductAsync(productVm);
                    TempData["SuccessMessage"] = "Product updated successfully!";
                    return RedirectToAction(nameof(Details), new { id });
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"Error updating product: {ex.Message}");
                }
            }

            ViewBag.Vendors = await _genericService.GetAllVendorsAsync();
            return View(productVm);
        }

        // POST: Product/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                await _productService.DeleteProductAsync(id);
                TempData["SuccessMessage"] = "Product deleted successfully!";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error deleting product: {ex.Message}. Products with stock or transaction history cannot be removed.";
            }
            return RedirectToAction(nameof(Index));
        }

        // ----- Variants -----

        // GET: Product/AddVariant?productId=5
        public async Task<IActionResult> AddVariant(int productId)
        {
            var product = await _productService.GetProductByIdAsync(productId);
            if (product == null)
            {
                return NotFound();
            }

            await LoadAttributesAsync();
            ViewBag.ProductName = product.Name;
            return View("VariantForm", new ProductVariantViewModel { ProductId = productId, IsActive = true });
        }

        // GET: Product/EditVariant/5
        public async Task<IActionResult> EditVariant(int id)
        {
            var variant = await _productService.GetVariantByIdAsync(id);
            if (variant == null)
            {
                return NotFound();
            }

            await LoadAttributesAsync();
            ViewBag.ProductName = variant.ProductName;
            return View("VariantForm", variant);
        }

        // POST: Product/SaveVariant — create or update depending on ProductVariantId
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveVariant(ProductVariantViewModel vm)
        {
            if (ModelState.IsValid)
            {
                var result = vm.ProductVariantId == 0
                    ? await _productService.CreateVariantAsync(vm)
                    : await _productService.UpdateVariantAsync(vm);

                if (result.IsSuccess)
                {
                    if (result.Data is int variantId)
                    {
                        await GenerateVariantBarcodesAsync(variantId);
                    }
                    TempData["SuccessMessage"] = vm.ProductVariantId == 0 ? "Variant created." : "Variant updated.";
                    return RedirectToAction(nameof(Details), new { id = vm.ProductId });
                }
                ModelState.AddModelError("", result.ErrorMessage ?? "Error saving variant.");
            }

            await LoadAttributesAsync();
            var product = await _productService.GetProductByIdAsync(vm.ProductId);
            ViewBag.ProductName = product?.Name ?? string.Empty;
            return View("VariantForm", vm);
        }

        // POST: Product/DeleteVariant
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteVariant(int id, int productId)
        {
            var result = await _productService.DeleteVariantAsync(id);
            TempData[result.IsSuccess ? "SuccessMessage" : "ErrorMessage"] =
                result.IsSuccess ? "Variant deleted." : result.ErrorMessage;
            return RedirectToAction(nameof(Details), new { id = productId });
        }

        // GET: Product/PrintBarcode/5 — per variant
        public async Task<IActionResult> PrintBarcode(int id)
        {
            var variant = await _productService.GetVariantByIdAsync(id);
            if (variant == null)
            {
                return NotFound();
            }
            if (string.IsNullOrEmpty(variant.BarcodeImagePath))
            {
                await GenerateVariantBarcodesAsync(id);
                variant = await _productService.GetVariantByIdAsync(id);
            }
            return View(variant);
        }

        // AJAX: variant search for purchase/sale line dropdowns
        [HttpGet]
        public async Task<IActionResult> SearchVariants(string? term)
        {
            var variants = await _productService.SearchVariantsAsync(term);
            return Json(variants.Select(v => new
            {
                id = v.ProductVariantId,
                name = $"{v.ProductName} - {v.VariantName}",
                sku = v.Sku,
                purchasePrice = v.PurchasePrice,
                sellingPrice = v.SellingPrice,
                stock = v.TotalStock
            }));
        }

        // ----- Helpers -----

        // Returns false (with a model error) when an uploaded file is not a valid image
        private async Task<bool> TryUploadImageAsync(ProductViewModel productVm)
        {
            if (productVm.ImageFile == null || productVm.ImageFile.Length == 0)
            {
                return true;
            }

            if (!_utilityService.IsValidImage(productVm.ImageFile))
            {
                ModelState.AddModelError("", "Invalid image file. Please upload a valid image file (JPG, PNG, GIF, BMP, WEBP) under 5MB.");
                return false;
            }

            productVm.ImagePath = await _utilityService.UploadImageAsync(productVm.ImageFile);
            return true;
        }

        private async Task LoadAttributesAsync()
        {
            ViewBag.Attributes = await _context.ProductAttributes
                .Include(a => a.Values)
                .Where(a => a.IsActive && !a.IsDeleted)
                .OrderBy(a => a.Name)
                .ToListAsync();
        }

        // Generates barcode + QR images for a variant and stores their paths
        private async Task GenerateVariantBarcodesAsync(int variantId)
        {
            try
            {
                var variant = await _context.ProductVariants
                    .Include(v => v.Product)
                    .FirstOrDefaultAsync(v => v.ProductVariantId == variantId);
                if (variant == null) return;

                var code = string.IsNullOrEmpty(variant.Barcode) ? variant.Sku : variant.Barcode;

                var barcodeBytes = _utilityService.GenerateBarcode(code);
                var barcodeDir = Path.Combine(_utilityService.GetImagePath(""), "ProductBarcodes");
                Directory.CreateDirectory(barcodeDir);
                var barcodeFileName = $"barcode_v{variant.ProductVariantId}.png";
                await System.IO.File.WriteAllBytesAsync(Path.Combine(barcodeDir, barcodeFileName), barcodeBytes);
                variant.BarcodeImagePath = $"/ProductBarcodes/{barcodeFileName}";

                var info = $"Product: {variant.Product.Name}\nVariant: {variant.VariantName}\nSKU: {variant.Sku}";
                var qrBytes = _utilityService.GenerateQRCode(info);
                var qrDir = Path.Combine(_utilityService.GetImagePath(""), "ProductQR");
                Directory.CreateDirectory(qrDir);
                var qrFileName = $"qr_v{variant.ProductVariantId}.png";
                await System.IO.File.WriteAllBytesAsync(Path.Combine(qrDir, qrFileName), qrBytes);
                variant.QRCodeImagePath = $"/ProductQR/{qrFileName}";

                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                // Barcode generation must never block variant creation
                TempData["WarningMessage"] = $"Barcode/QR code generation failed: {ex.Message}";
            }
        }
    }
}

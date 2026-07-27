using IMS.Models;
using IMS.Services;
using IMS.ViewModels;
using Microsoft.AspNetCore.Mvc;
using System.IO;

namespace IMS.Controllers
{
    public class ProductController : Controller
    {
        private readonly ProductService _productService;
        private readonly UnitConversionService _unitConversionService;
        private readonly UtilityService _utilityService;
        private readonly UnitManagementService _unitManagementService;

        public ProductController(ProductService productService, UnitConversionService unitConversionService,
            UtilityService utilityService, UnitManagementService unitManagementService)
        {
            _productService = productService;
            _unitConversionService = unitConversionService;
            _utilityService = utilityService;
            _unitManagementService = unitManagementService;
        }

        // GET: Product
        public async Task<IActionResult> Index()
        {
            var products = await _productService.GetAllProductsAsync();
            return View(products);
        }

        // GET: Product/Details/5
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
            ViewBag.Units = await _unitConversionService.GetAllUnitConversionsAsync();
            return View(new ProductViewModel());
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
                    // Handle image upload
                    if (productVm.ImageFile != null && productVm.ImageFile.Length > 0)
                    {
                        if (_utilityService.IsValidImage(productVm.ImageFile))
                        {
                            var imagePath = await _utilityService.UploadImageAsync(productVm.ImageFile);
                            productVm.ImagePath = imagePath;
                        }
                        else
                        {
                            ModelState.AddModelError("", "Invalid image file. Please upload a valid image file (JPG, PNG, GIF, BMP, WEBP) under 5MB.");
                            ViewBag.Units = await _unitConversionService.GetAllUnitConversionsAsync();
                            return View(productVm);
                        }
                    }

                    var createdProduct = await _productService.CreateProductAsync(productVm, Request.Form);
                    await GenerateProductBarcodesAsync(createdProduct);
                    
                    TempData["SuccessMessage"] = "Product created successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"Error creating product: {ex.Message}");
                }
            }
            
            ViewBag.Units = await _unitConversionService.GetAllUnitConversionsAsync();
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
            
            ViewBag.Units = await _unitConversionService.GetAllUnitConversionsAsync();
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
                    await _productService.UpdateProductAsync(productVm);
                    TempData["SuccessMessage"] = "Product updated successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"Error updating product: {ex.Message}");
                }
            }
            
            ViewBag.Units = await _unitConversionService.GetAllUnitConversionsAsync();
            return View(productVm);
        }

        // GET: Product/Delete/5
        public async Task<IActionResult> Delete(int id)
        {
            var product = await _productService.GetProductByIdAsync(id);
            if (product == null)
            {
                return NotFound();
            }
            return View(product);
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
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error deleting product: {ex.Message}";
                return RedirectToAction(nameof(Index));
            }
        }

        private async Task GenerateProductBarcodesAsync(ProductViewModel product)
        {
            try
            {
                if (!string.IsNullOrEmpty(product.ProductCode))
                {
                    // Generate barcode
                    var barcodeBytes = _utilityService.GenerateBarcode(product.ProductCode);
                    var barcodeFileName = $"barcode_{product.ProductId}.png";
                    var fullBarcodePath = Path.Combine(_utilityService.GetImagePath(""), "ProductBarcodes");
                    
                    if (!Directory.Exists(fullBarcodePath))
                    {
                        Directory.CreateDirectory(fullBarcodePath);
                    }
                    
                    var barcodeFilePath = Path.Combine(fullBarcodePath, barcodeFileName);
                    await System.IO.File.WriteAllBytesAsync(barcodeFilePath, barcodeBytes);
                    product.BarcodeImagePath = $"/ProductBarcodes/{barcodeFileName}";

                    // Generate QR code
                    var productInfo = $"Product: {product.Name}\\nCode: {product.ProductCode}\\nDescription: {product.Description}";
                    var qrBytes = _utilityService.GenerateQRCode(productInfo);
                    var qrFileName = $"qr_{product.ProductId}.png";
                    var fullQrPath = Path.Combine(_utilityService.GetImagePath(""), "ProductQR");
                    
                    if (!Directory.Exists(fullQrPath))
                    {
                        Directory.CreateDirectory(fullQrPath);
                    }
                    
                    var qrFilePath = Path.Combine(fullQrPath, qrFileName);
                    await System.IO.File.WriteAllBytesAsync(qrFilePath, qrBytes);
                    product.QRCodeImagePath = $"/ProductQR/{qrFileName}";

                    // Update product with barcode and QR code paths
                    await _productService.UpdateProductAsync(product);
                }
            }
            catch (Exception ex)
            {
                // Log the error but don't fail the product creation
                TempData["WarningMessage"] = $"Barcode/QR code generation failed: {ex.Message}";
            }
        }

        // GET: Product/PrintBarcode/5
        public async Task<IActionResult> PrintBarcode(int id)
        {
            var product = await _productService.GetProductByIdAsync(id);
            if (product == null)
            {
                return NotFound();
            }
            return View(product);
        }
    }
}
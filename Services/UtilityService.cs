using AutoMapper;
using IMS.Data;
using IMS.Models;
using IMS.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Hosting;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using ZXing;
using ZXing.Common;
using ZXing.Rendering;

namespace IMS.Services
{
    public class UtilityService
    {
        private readonly ApplicationDbContext _context;
        private readonly IMapper _mapper;
        private readonly IWebHostEnvironment _environment;
        private readonly string _imageFolder = "ProductImages";

        public UtilityService(ApplicationDbContext context, IMapper mapper, IWebHostEnvironment environment)
        {
            _context = context;
            _mapper = mapper;
            _environment = environment;
        }

        // Code Generation Methods
        /// <summary>
        /// Generates a unique product code
        /// Format: PRD-YYYYMMDD-XXXX where XXXX is sequential number
        /// </summary>
        /// <returns>Unique product code</returns>
        public async Task<string> GenerateProductCodeAsync()
        {
            try
            {
                var datePrefix = DateTime.Now.ToString("yyyyMMdd");
                var prefix = $"PRD-{datePrefix}-";
                
                // Get the highest existing number for today
                var existingCodes = await _context.Products
                    .Where(p => p.ProductCode != null && p.ProductCode.StartsWith(prefix))
                    .Select(p => p.ProductCode)
                    .ToListAsync();

                int nextNumber = 1;
                
                if (existingCodes.Any())
                {
                    var maxNumber = existingCodes
                        .Where(code => !string.IsNullOrEmpty(code))
                        .Select(code => 
                        {
                            var parts = code.Split('-');
                            return parts.Length >= 3 && int.TryParse(parts[2], out int num) ? num : 0;
                        })
                        .DefaultIfEmpty(0)
                        .Max();
                    
                    nextNumber = maxNumber + 1;
                }

                var generatedCode = $"{prefix}{nextNumber:D4}";
                
                // Verify uniqueness (extra safety check)
                var isUnique = await IsCodeUniqueAsync(generatedCode, "product");
                if (!isUnique)
                {
                    // If not unique, try with timestamp suffix
                    generatedCode = $"PRD-{DateTime.Now:yyyyMMddHHmmss}";
                }

                return generatedCode;
            }
            catch (Exception)
            {
                // Fallback to timestamp-based code if database query fails
                return $"PRD-{DateTime.Now:yyyyMMddHHmmss}";
            }
        }

        /// <summary>
        /// Generates a unique customer code
        /// Format: CUS-YYYYMMDD-XXXX where XXXX is sequential number
        /// </summary>
        /// <returns>Unique customer code</returns>
        public async Task<string> GenerateCustomerCodeAsync()
        {
            try
            {
                var datePrefix = DateTime.Now.ToString("yyyyMMdd");
                var prefix = $"CUS-{datePrefix}-";
                
                // Get the highest existing number for today
                var existingCodes = await _context.Customers
                    .Where(c => c.CustomerCode != null && c.CustomerCode.StartsWith(prefix))
                    .Select(c => c.CustomerCode)
                    .ToListAsync();

                int nextNumber = 1;
                
                if (existingCodes.Any())
                {
                    var maxNumber = existingCodes
                        .Where(code => !string.IsNullOrEmpty(code))
                        .Select(code => 
                        {
                            var parts = code!.Split('-');
                            return parts.Length >= 3 && int.TryParse(parts[2], out int num) ? num : 0;
                        })
                        .DefaultIfEmpty(0)
                        .Max();
                    
                    nextNumber = maxNumber + 1;
                }

                var generatedCode = $"{prefix}{nextNumber:D4}";
                
                // Verify uniqueness
                var isUnique = await IsCodeUniqueAsync(generatedCode, "customer");
                if (!isUnique)
                {
                    generatedCode = $"CUS-{DateTime.Now:yyyyMMddHHmmss}";
                }

                return generatedCode;
            }
            catch (Exception)
            {
                return $"CUS-{DateTime.Now:yyyyMMddHHmmss}";
            }
        }

        /// <summary>
        /// Generates a unique vendor code
        /// Format: VEN-YYYYMMDD-XXXX where XXXX is sequential number
        /// </summary>
        /// <returns>Unique vendor code</returns>
        public async Task<string> GenerateVendorCodeAsync()
        {
            try
            {
                var datePrefix = DateTime.Now.ToString("yyyyMMdd");
                var prefix = $"VEN-{datePrefix}-";
                
                // Get the highest existing number for today
                var existingCodes = await _context.Vendors
                    .Where(v => v.VendorCode != null && v.VendorCode.StartsWith(prefix))
                    .Select(v => v.VendorCode)
                    .ToListAsync();

                int nextNumber = 1;
                
                if (existingCodes.Any())
                {
                    var maxNumber = existingCodes
                        .Where(code => !string.IsNullOrEmpty(code))
                        .Select(code => 
                        {
                            var parts = code!.Split('-');
                            return parts.Length >= 3 && int.TryParse(parts[2], out int num) ? num : 0;
                        })
                        .DefaultIfEmpty(0)
                        .Max();
                    
                    nextNumber = maxNumber + 1;
                }

                var generatedCode = $"{prefix}{nextNumber:D4}";
                
                // Verify uniqueness
                var isUnique = await IsCodeUniqueAsync(generatedCode, "vendor");
                if (!isUnique)
                {
                    generatedCode = $"VEN-{DateTime.Now:yyyyMMddHHmmss}";
                }

                return generatedCode;
            }
            catch (Exception)
            {
                return $"VEN-{DateTime.Now:yyyyMMddHHmmss}";
            }
        }

        /// <summary>
        /// Generates a unique purchase code
        /// Format: PUR-YYYYMMDD-HHMMSS
        /// </summary>
        /// <returns>Unique purchase code</returns>
        public string GeneratePurchaseCode()
        {
            return $"PUR-{DateTime.Now:yyyyMMdd-HHmmss}";
        }

        /// <summary>
        /// Generates a unique sale code
        /// Format: SAL-YYYYMMDD-HHMMSS
        /// </summary>
        /// <returns>Unique sale code</returns>
        public string GenerateSaleCode()
        {
            return $"SAL-{DateTime.Now:yyyyMMdd-HHmmss}";
        }

        /// <summary>
        /// Generates a unique warehouse code
        /// Format: WH-XXXX where XXXX is sequential number
        /// </summary>
        /// <returns>Unique warehouse code</returns>
        public async Task<string> GenerateWarehouseCodeAsync()
        {
            try
            {
                var prefix = "WH-";
                
                // Get the highest existing number
                var existingCodes = await _context.Warehouses
                    .Where(w => w.Code != null && w.Code.StartsWith(prefix))
                    .Select(w => w.Code)
                    .ToListAsync();

                int nextNumber = 1;
                
                if (existingCodes.Any())
                {
                    var maxNumber = existingCodes
                        .Where(code => !string.IsNullOrEmpty(code))
                        .Select(code => 
                        {
                            var parts = code.Split('-');
                            return parts.Length >= 2 && int.TryParse(parts[1], out int num) ? num : 0;
                        })
                        .DefaultIfEmpty(0)
                        .Max();
                    
                    nextNumber = maxNumber + 1;
                }

                var generatedCode = $"{prefix}{nextNumber:D4}";
                
                // Verify uniqueness
                var isUnique = await IsCodeUniqueAsync(generatedCode, "warehouse");
                if (!isUnique)
                {
                    generatedCode = $"WH-{DateTime.Now:HHmmss}";
                }

                return generatedCode;
            }
            catch (Exception)
            {
                return $"WH-{DateTime.Now:HHmmss}";
            }
        }

        /// <summary>
        /// Generates a unique inventory transaction code
        /// Format: INV-YYYYMMDD-HHMMSS
        /// </summary>
        /// <returns>Unique inventory transaction code</returns>
        public string GenerateInventoryTransactionCode()
        {
            return $"INV-{DateTime.Now:yyyyMMdd-HHmmss}";
        }

        /// <summary>
        /// Generates a unique journal entry code
        /// Format: JE-YYYYMMDD-HHMMSS
        /// </summary>
        /// <returns>Unique journal entry code</returns>
        public string GenerateJournalEntryCode()
        {
            return $"JE-{DateTime.Now:yyyyMMdd-HHmmss}";
        }

        /// <summary>
        /// Generates a unique transaction item code
        /// Format: TI-YYYYMMDD-HHMMSS
        /// </summary>
        /// <returns>Unique transaction item code</returns>
        public string GenerateTransactionItemCode()
        {
            return $"TI-{DateTime.Now:yyyyMMdd-HHmmss}";
        }

        /// <summary>
        /// Validates if a code is unique for a specific entity type
        /// </summary>
        /// <param name="code">Code to validate</param>
        /// <param name="entityType">Type of entity (Product, Customer, Vendor, etc.)</param>
        /// <returns>True if unique, false if already exists</returns>
        public async Task<bool> IsCodeUniqueAsync(string code, string entityType)
        {
            if (string.IsNullOrEmpty(code))
                return false;

            try
            {
                return entityType.ToLower() switch
                {
                    "product" => !await _context.Products.AnyAsync(p => p.ProductCode != null && p.ProductCode == code),
                    "customer" => !await _context.Customers.AnyAsync(c => c.CustomerCode != null && c.CustomerCode == code),
                    "vendor" => !await _context.Vendors.AnyAsync(v => v.VendorCode != null && v.VendorCode == code),
                    "warehouse" => !await _context.Warehouses.AnyAsync(w => w.Code != null && w.Code == code),
                    "purchase" => !await _context.PurchaseTransactions.AnyAsync(p => p.PurchaseCode != null && p.PurchaseCode == code),
                    "sale" => !await _context.SaleTransactions.AnyAsync(s => s.SaleCode != null && s.SaleCode == code),
                    "journalentry" => !await _context.JournalEntries.AnyAsync(j => j.EntryCode != null && j.EntryCode == code),
                    _ => true
                };
            }
            catch (Exception)
            {
                // If database query fails, assume not unique for safety
                return false;
            }
        }

        /// <summary>
        /// Generates a custom code with specified prefix and format
        /// </summary>
        /// <param name="prefix">Code prefix</param>
        /// <param name="dateFormat">Date format (default: yyyyMMdd)</param>
        /// <param name="numberLength">Length of sequential number (default: 4)</param>
        /// <param name="entityTable">Entity table name for uniqueness check</param>
        /// <returns>Generated custom code</returns>
        public async Task<string> GenerateCustomCodeAsync(
            string prefix, 
            string dateFormat = "yyyyMMdd", 
            int numberLength = 4,
            string? entityTable = null)
        {
            var datePrefix = DateTime.Now.ToString(dateFormat);
            var fullPrefix = $"{prefix}-{datePrefix}-";
            
            int nextNumber = 1;
            
            if (!string.IsNullOrEmpty(entityTable))
            {
                // This would require reflection or specific implementation per entity
                // For now, we'll implement basic sequential logic
                nextNumber = await GetNextSequentialNumberAsync(fullPrefix, entityTable);
            }

            return $"{fullPrefix}{nextNumber.ToString($"D{numberLength}")}";
        }

        private async Task<int> GetNextSequentialNumberAsync(string prefix, string entityTable)
        {
            try
            {
                int nextNumber = 1;
                
                switch (entityTable.ToLower())
                {
                    case "products":
                        var existingProductCodes = await _context.Products
                            .Where(p => p.ProductCode != null && p.ProductCode.StartsWith(prefix))
                            .Select(p => p.ProductCode)
                            .ToListAsync();
                        
                        if (existingProductCodes.Any())
                        {
                            var productMaxNumber = existingProductCodes
                                .Where(code => !string.IsNullOrEmpty(code))
                                .Select(code => 
                                {
                                    var parts = code.Split('-');
                                    return parts.Length >= 3 && int.TryParse(parts[2], out int num) ? num : 0;
                                })
                                .DefaultIfEmpty(0)
                                .Max();
                            
                            nextNumber = productMaxNumber + 1;
                        }
                        break;

                    case "customers":
                        var existingCustomerCodes = await _context.Customers
                            .Where(c => c.CustomerCode != null && c.CustomerCode.StartsWith(prefix))
                            .Select(c => c.CustomerCode)
                            .ToListAsync();
                        
                        if (existingCustomerCodes.Any())
                        {
                            var customerMaxNumber = existingCustomerCodes
                                .Where(code => !string.IsNullOrEmpty(code))
                                .Select(code => 
                                {
                                    var parts = code!.Split('-');
                                    return parts.Length >= 3 && int.TryParse(parts[2], out int num) ? num : 0;
                                })
                                .DefaultIfEmpty(0)
                                .Max();
                                                    
                            nextNumber = customerMaxNumber + 1;
                        }
                        break;

                    case "vendors":
                        var existingVendorCodes = await _context.Vendors
                            .Where(v => v.VendorCode != null && v.VendorCode.StartsWith(prefix))
                            .Select(v => v.VendorCode)
                            .ToListAsync();
                        
                        if (existingVendorCodes.Any())
                        {
                            var vendorMaxNumber = existingVendorCodes
                                .Where(code => !string.IsNullOrEmpty(code))
                                .Select(code => 
                                {
                                    var parts = code!.Split('-');
                                    return parts.Length >= 3 && int.TryParse(parts[2], out int num) ? num : 0;
                                })
                                .DefaultIfEmpty(0)
                                .Max();
                                                    
                            nextNumber = vendorMaxNumber + 1;
                        }
                        break;

                    case "warehouses":
                        var existingWarehouseCodes = await _context.Warehouses
                            .Where(w => w.Code != null && w.Code.StartsWith(prefix))
                            .Select(w => w.Code)
                            .ToListAsync();
                        
                        if (existingWarehouseCodes.Any())
                        {
                            var warehouseMaxNumber = existingWarehouseCodes
                                .Where(code => !string.IsNullOrEmpty(code))
                                .Select(code => 
                                {
                                    var parts = code.Split('-');
                                    return parts.Length >= 2 && int.TryParse(parts[1], out int num) ? num : 0;
                                })
                                .DefaultIfEmpty(0)
                                .Max();
                            
                            nextNumber = warehouseMaxNumber + 1;
                        }
                        break;

                    default:
                        // For unknown entities, start with 1
                        break;
                }

                return nextNumber;
            }
            catch (Exception)
            {
                // Return 1 if any error occurs
                return 1;
            }
        }

        // Image Handling Methods
        /// <summary>
        /// Uploads an image file and returns the file path
        /// </summary>
        /// <param name="imageFile">The image file to upload</param>
        /// <param name="fileName">Optional custom file name</param>
        /// <returns>Path to the uploaded image or null if upload failed</returns>
        public async Task<string?> UploadImageAsync(IFormFile imageFile, string? fileName = null)
        {
            if (imageFile == null || imageFile.Length == 0)
                return null;

            // Validate file type
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp" };
            var fileExtension = Path.GetExtension(imageFile.FileName).ToLowerInvariant();
            
            if (!allowedExtensions.Contains(fileExtension))
                throw new ArgumentException("Invalid file type. Only image files are allowed.");

            // Validate file size (5MB limit)
            if (imageFile.Length > 5 * 1024 * 1024)
                throw new ArgumentException("File size exceeds 5MB limit.");

            try
            {
                // Create images directory if it doesn't exist
                var imagesPath = Path.Combine(_environment.WebRootPath, _imageFolder);
                if (!Directory.Exists(imagesPath))
                {
                    Directory.CreateDirectory(imagesPath);
                }

                // Generate unique file name if not provided
                var uniqueFileName = fileName ?? $"{Guid.NewGuid()}{fileExtension}";
                var filePath = Path.Combine(imagesPath, uniqueFileName);

                // Save the file
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await imageFile.CopyToAsync(stream);
                }

                // Return relative path for web access
                return $"/{_imageFolder}/{uniqueFileName}";
            }
            catch (Exception ex)
            {
                throw new Exception($"Error uploading image: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Gets the full file path for an image
        /// </summary>
        /// <param name="relativePath">Relative path of the image</param>
        /// <returns>Full file system path</returns>
        public string GetImagePath(string relativePath)
        {
            if (string.IsNullOrEmpty(relativePath))
                return string.Empty;

            // Remove leading slash if present
            var cleanPath = relativePath.TrimStart('/');
            return Path.Combine(_environment.WebRootPath, cleanPath);
        }

        /// <summary>
        /// Checks if an image file exists
        /// </summary>
        /// <param name="relativePath">Relative path of the image</param>
        /// <returns>True if file exists, false otherwise</returns>
        public bool ImageExists(string relativePath)
        {
            if (string.IsNullOrEmpty(relativePath))
                return false;

            var fullPath = GetImagePath(relativePath);
            return File.Exists(fullPath);
        }

        /// <summary>
        /// Deletes an image file
        /// </summary>
        /// <param name="relativePath">Relative path of the image to delete</param>
        /// <returns>True if deleted successfully, false otherwise</returns>
        public bool DeleteImage(string relativePath)
        {
            if (string.IsNullOrEmpty(relativePath))
                return false;

            try
            {
                var fullPath = GetImagePath(relativePath);
                if (File.Exists(fullPath))
                {
                    File.Delete(fullPath);
                    return true;
                }
                return false;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Gets all images from the images folder
        /// </summary>
        /// <returns>List of image paths</returns>
        public List<string> GetAllImages()
        {
            var imagesPath = Path.Combine(_environment.WebRootPath, _imageFolder);
            var images = new List<string>();

            if (Directory.Exists(imagesPath))
            {
                var files = Directory.GetFiles(imagesPath);
                foreach (var file in files)
                {
                    var fileName = Path.GetFileName(file);
                    images.Add($"/{_imageFolder}/{fileName}");
                }
            }

            return images;
        }

        /// <summary>
        /// Validates if a file is a valid image
        /// </summary>
        /// <param name="imageFile">The file to validate</param>
        /// <returns>True if valid image, false otherwise</returns>
        public bool IsValidImage(IFormFile imageFile)
        {
            if (imageFile == null || imageFile.Length == 0)
                return false;

            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp" };
            var fileExtension = Path.GetExtension(imageFile.FileName).ToLowerInvariant();
            
            return allowedExtensions.Contains(fileExtension) && imageFile.Length <= 5 * 1024 * 1024;
        }

        // Barcode/QR Code Methods
        /// <summary>
        /// Generates a barcode image for a product
        /// </summary>
        /// <param name="productCode">Product code to encode in barcode</param>
        /// <param name="width">Width of the barcode image</param>
        /// <param name="height">Height of the barcode image</param>
        /// <returns>Byte array containing the barcode image</returns>
        public byte[] GenerateBarcode(string productCode, int width = 300, int height = 120)
        {
            try
            {
                var writer = new BarcodeWriterPixelData
                {
                    Format = BarcodeFormat.CODE_128,
                    Options = new EncodingOptions
                    {
                        Width = width,
                        Height = height,
                        Margin = 10
                    }
                };

                var pixelData = writer.Write(productCode);
                
                // Convert to bitmap
                using (var bitmap = new Bitmap(pixelData.Width, pixelData.Height, PixelFormat.Format32bppRgb))
                {
                    var bitmapData = bitmap.LockBits(
                        new Rectangle(0, 0, pixelData.Width, pixelData.Height),
                        ImageLockMode.WriteOnly,
                        PixelFormat.Format32bppRgb);

                    try
                    {
                        System.Runtime.InteropServices.Marshal.Copy(pixelData.Pixels, 0, bitmapData.Scan0, pixelData.Pixels.Length);
                    }
                    finally
                    {
                        bitmap.UnlockBits(bitmapData);
                    }

                    // Convert to byte array
                    using (var memoryStream = new MemoryStream())
                    {
                        bitmap.Save(memoryStream, ImageFormat.Png);
                        return memoryStream.ToArray();
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Error generating barcode: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Generates a QR code image for a product
        /// </summary>
        /// <param name="productInfo">Product information to encode in QR code</param>
        /// <param name="size">Size of the QR code image</param>
        /// <returns>Byte array containing the QR code image</returns>
        public byte[] GenerateQRCode(string productInfo, int size = 200)
        {
            try
            {
                var writer = new BarcodeWriterPixelData
                {
                    Format = BarcodeFormat.QR_CODE,
                    Options = new EncodingOptions
                    {
                        Width = size,
                        Height = size,
                        Margin = 1
                    }
                };

                var pixelData = writer.Write(productInfo);
                
                // Convert to bitmap
                using (var bitmap = new Bitmap(pixelData.Width, pixelData.Height, PixelFormat.Format32bppRgb))
                {
                    var bitmapData = bitmap.LockBits(
                        new Rectangle(0, 0, pixelData.Width, pixelData.Height),
                        ImageLockMode.WriteOnly,
                        PixelFormat.Format32bppRgb);

                    try
                    {
                        System.Runtime.InteropServices.Marshal.Copy(pixelData.Pixels, 0, bitmapData.Scan0, pixelData.Pixels.Length);
                    }
                    finally
                    {
                        bitmap.UnlockBits(bitmapData);
                    }

                    // Convert to byte array
                    using (var memoryStream = new MemoryStream())
                    {
                        bitmap.Save(memoryStream, ImageFormat.Png);
                        return memoryStream.ToArray();
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Error generating QR code: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Saves barcode image to file
        /// </summary>
        /// <param name="productCode">Product code</param>
        /// <param name="filePath">File path to save the barcode</param>
        /// <param name="width">Width of barcode</param>
        /// <param name="height">Height of barcode</param>
        public void SaveBarcodeToFile(string productCode, string filePath, int width = 300, int height = 120)
        {
            var barcodeBytes = GenerateBarcode(productCode, width, height);
            File.WriteAllBytes(filePath, barcodeBytes);
        }

        /// <summary>
        /// Saves QR code image to file
        /// </summary>
        /// <param name="productInfo">Product information</param>
        /// <param name="filePath">File path to save the QR code</param>
        /// <param name="size">Size of QR code</param>
        public void SaveQRCodeToFile(string productInfo, string filePath, int size = 200)
        {
            var qrBytes = GenerateQRCode(productInfo, size);
            File.WriteAllBytes(filePath, qrBytes);
        }

        /// <summary>
        /// Generates printable barcode HTML
        /// </summary>
        /// <param name="productCode">Product code</param>
        /// <param name="productName">Product name</param>
        /// <param name="price">Product price (optional)</param>
        /// <returns>HTML string for printable barcode</returns>
        public string GeneratePrintableBarcode(string productCode, string productName, decimal? price = null)
        {
            var barcodeBytes = GenerateBarcode(productCode);
            var base64Barcode = Convert.ToBase64String(barcodeBytes);
            
            var html = $@"
<!DOCTYPE html>
<html>
<head>
    <title>Product Barcode - {productCode}</title>
    <style>
        body {{ 
            font-family: Arial, sans-serif; 
            margin: 20px; 
            text-align: center;
        }}
        .barcode-container {{ 
            border: 1px solid #ccc; 
            padding: 20px; 
            margin: 10px; 
            display: inline-block;
        }}
        .product-code {{ 
            font-size: 18px; 
            font-weight: bold; 
            margin: 10px 0;
        }}
        .product-name {{ 
            font-size: 16px; 
            margin: 5px 0;
        }}
        .product-price {{ 
            font-size: 20px; 
            font-weight: bold; 
            color: #e74c3c;
            margin: 10px 0;
        }}
        .barcode {{ 
            margin: 15px 0;
        }}
        @media print {{
            body {{ margin: 0; }}
            .no-print {{ display: none; }}
        }}
    </style>
</head>
<body>
    <div class='barcode-container'>
        <div class='product-code'>{productCode}</div>
        <div class='product-name'>{productName}</div>";
            
            if (price.HasValue)
            {
                html += $"<div class='product-price'>Price: {price.Value:C}</div>";
            }
            
            html += $@"
        <div class='barcode'>
            <img src='data:image/png;base64,{base64Barcode}' alt='Barcode for {productCode}' />
        </div>
        <div>Scan to view product details</div>
    </div>
    
    <div class='no-print' style='margin-top: 20px;'>
        <button onclick='window.print()'>Print Barcode</button>
        <button onclick='window.close()'>Close</button>
    </div>
</body>
</html>";

            return html;
        }

        /// <summary>
        /// Generates printable QR code HTML
        /// </summary>
        /// <param name="productInfo">Product information</param>
        /// <param name="productName">Product name</param>
        /// <returns>HTML string for printable QR code</returns>
        public string GeneratePrintableQRCode(string productInfo, string productName)
        {
            var qrBytes = GenerateQRCode(productInfo);
            var base64QR = Convert.ToBase64String(qrBytes);
            
            var html = $@"
<!DOCTYPE html>
<html>
<head>
    <title>Product QR Code - {productName}</title>
    <style>
        body {{ 
            font-family: Arial, sans-serif; 
            margin: 20px; 
            text-align: center;
        }}
        .qr-container {{ 
            border: 1px solid #ccc; 
            padding: 20px; 
            margin: 10px; 
            display: inline-block;
        }}
        .product-name {{ 
            font-size: 18px; 
            font-weight: bold; 
            margin: 10px 0;
        }}
        .product-info {{ 
            font-size: 14px; 
            margin: 5px 0;
            color: #666;
        }}
        .qr-code {{ 
            margin: 15px 0;
        }}
        @media print {{
            body {{ margin: 0; }}
            .no-print {{ display: none; }}
        }}
    </style>
</head>
<body>
    <div class='qr-container'>
        <div class='product-name'>{productName}</div>
        <div class='product-info'>{productInfo}</div>
        <div class='qr-code'>
            <img src='data:image/png;base64,{base64QR}' alt='QR Code for {productName}' />
        </div>
        <div>Scan to view product details</div>
    </div>
    
    <div class='no-print' style='margin-top: 20px;'>
        <button onclick='window.print()'>Print QR Code</button>
        <button onclick='window.close()'>Close</button>
    </div>
</body>
</html>";

            return html;
        }

        /// <summary>
        /// Validates if a product code is valid for barcode generation
        /// </summary>
        /// <param name="productCode">Product code to validate</param>
        /// <returns>True if valid, false otherwise</returns>
        public bool IsValidProductCode(string productCode)
        {
            return !string.IsNullOrEmpty(productCode) && productCode.Length >= 3 && productCode.Length <= 50;
        }
    }
}
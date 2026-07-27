using AutoMapper;
using IMS.Data;
using IMS.Models;
using IMS.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace IMS.Services
{
    public class ProductService
    {
        private readonly ApplicationDbContext _context;
        private readonly IMapper _mapper;
        private readonly UtilityService _utilityService;
        private readonly UnitManagementService _unitManagementService;

        public ProductService(ApplicationDbContext context, IMapper mapper, 
            UtilityService utilityService, UnitManagementService unitManagementService)
        {
            _context = context;
            _mapper = mapper;
            _utilityService = utilityService;
            _unitManagementService = unitManagementService;
        }

        public async Task<IEnumerable<ProductViewModel>> GetAllProductsAsync()
        {
            var products = await _context.Products
                .ToListAsync();
            return _mapper.Map<IEnumerable<ProductViewModel>>(products);
        }

        public async Task<ProductViewModel?> GetProductByIdAsync(int id)
        {
            var product = await _context.Products
                .FirstOrDefaultAsync(p => p.ProductId == id);
            
            if (product == null) return null;
            
            return _mapper.Map<ProductViewModel>(product);
        }

        public async Task<ProductViewModel> CreateProductAsync(ProductViewModel productVm, IFormCollection? form = null)
        {
            // Generate product code automatically
            productVm.ProductCode = await _utilityService.GenerateProductCodeAsync();
            
            // Ensure product code is not null or empty
            if (string.IsNullOrEmpty(productVm.ProductCode))
            {
                productVm.ProductCode = $"PRD{DateTime.Now:yyyyMMddHHmmss}";
            }

            var product = _mapper.Map<Product>(productVm);
            product.CreatedDate = DateTime.UtcNow;
            
            _context.Products.Add(product);
            await _context.SaveChangesAsync();
            
            // Handle unit assignments if form data is provided
            if (form != null)
            {
                await HandleUnitAssignmentsAsync(product.ProductId, form);
            }
            
            return _mapper.Map<ProductViewModel>(product);
        }

        public async Task<ProductViewModel> UpdateProductAsync(ProductViewModel productVm)
        {
            var product = await _context.Products
                .FirstOrDefaultAsync(p => p.ProductId == productVm.ProductId);
            if (product == null)
                throw new InvalidOperationException("Product not found");

            _mapper.Map(productVm, product);
            await _context.SaveChangesAsync();
            
            return _mapper.Map<ProductViewModel>(product);
        }

        public async Task<bool> DeleteProductAsync(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null) return false;

            _context.Products.Remove(product);
            await _context.SaveChangesAsync();
            return true;
        }

        private async Task HandleUnitAssignmentsAsync(int productId, IFormCollection form)
        {
            try
            {
                var assignments = new List<ProductUnitAssignment>();
                
                // Process purchase units
                if (form?.ContainsKey("PurchaseUnitsData") == true)
                {
                    var purchaseData = System.Text.Json.JsonSerializer.Deserialize<List<dynamic>>(form["PurchaseUnitsData"].ToString() ?? "[]");
                    if (purchaseData != null)
                    {
                        foreach (var item in purchaseData)
                        {
                            assignments.Add(new ProductUnitAssignment
                            {
                                UnitConversionId = (int)item.unitId,
                                UsageContext = UnitUsageContext.Purchase,
                                IsDefault = (bool)item.isDefault,
                                DisplayOrder = assignments.Count
                            });
                        }
                    }
                }
                
                // Process sale units
                if (form?.ContainsKey("SaleUnitsData") == true)
                {
                    var saleData = System.Text.Json.JsonSerializer.Deserialize<List<dynamic>>(form["SaleUnitsData"].ToString() ?? "[]");
                    if (saleData != null)
                    {
                        foreach (var item in saleData)
                        {
                            assignments.Add(new ProductUnitAssignment
                            {
                                UnitConversionId = (int)item.unitId,
                                UsageContext = UnitUsageContext.Sale,
                                IsDefault = (bool)item.isDefault,
                                DisplayOrder = assignments.Count
                            });
                        }
                    }
                }
                
                // Process storage units
                if (form?.ContainsKey("StorageUnitsData") == true)
                {
                    var storageData = System.Text.Json.JsonSerializer.Deserialize<List<dynamic>>(form["StorageUnitsData"].ToString() ?? "[]");
                    if (storageData != null)
                    {
                        foreach (var item in storageData)
                        {
                            assignments.Add(new ProductUnitAssignment
                            {
                                UnitConversionId = (int)item.unitId,
                                UsageContext = UnitUsageContext.Storage,
                                IsDefault = (bool)item.isDefault,
                                DisplayOrder = assignments.Count
                            });
                        }
                    }
                }
                
                if (assignments.Any())
                {
                    await _unitManagementService.AssignUnitsToProductAsync(productId, assignments);
                }
            }
            catch (Exception ex)
            {
                // Log the error but don't fail product creation
                // In a real application, you'd use proper logging
                Console.WriteLine($"Unit configuration failed: {ex.Message}");
            }
        }
    }
}
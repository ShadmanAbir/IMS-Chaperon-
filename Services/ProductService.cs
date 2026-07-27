using AutoMapper;
using IMS.Data;
using IMS.Models;
using IMS.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace IMS.Services
{
    public class ProductService
    {
        private readonly ApplicationDbContext _context;
        private readonly IMapper _mapper;
        private readonly UtilityService _utilityService;

        public ProductService(ApplicationDbContext context, IMapper mapper, UtilityService utilityService)
        {
            _context = context;
            _mapper = mapper;
            _utilityService = utilityService;
        }

        public async Task<IEnumerable<ProductViewModel>> GetAllProductsAsync()
        {
            var products = await _context.Products
                .Include(p => p.Vendor)
                .Include(p => p.Variants).ThenInclude(v => v.Inventories)
                .Where(p => !p.IsDeleted)
                .ToListAsync();

            var result = new List<ProductViewModel>();
            foreach (var product in products)
            {
                var vm = _mapper.Map<ProductViewModel>(product);
                vm.Variants = _mapper.Map<List<ProductVariantViewModel>>(
                    product.Variants.Where(v => !v.IsDeleted).ToList());
                result.Add(vm);
            }
            return result;
        }

        public async Task<ProductViewModel?> GetProductByIdAsync(int id)
        {
            var product = await _context.Products
                .Include(p => p.Vendor)
                .Include(p => p.Variants).ThenInclude(v => v.AttributeValues).ThenInclude(av => av.AttributeValue).ThenInclude(pav => pav.Attribute)
                .Include(p => p.Variants).ThenInclude(v => v.Inventories)
                .FirstOrDefaultAsync(p => p.ProductId == id);

            if (product == null) return null;

            var vm = _mapper.Map<ProductViewModel>(product);
            vm.Variants = _mapper.Map<List<ProductVariantViewModel>>(
                product.Variants.Where(v => !v.IsDeleted).ToList());
            return vm;
        }

        public async Task<ProductViewModel> CreateProductAsync(ProductViewModel productVm)
        {
            // Generate product code automatically
            productVm.ProductCode = await _utilityService.GenerateProductCodeAsync();
            if (string.IsNullOrEmpty(productVm.ProductCode))
            {
                productVm.ProductCode = $"PRD{DateTime.Now:yyyyMMddHHmmss}";
            }

            var product = _mapper.Map<Product>(productVm);
            product.CreatedDate = DateTime.UtcNow;

            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            return _mapper.Map<ProductViewModel>(product);
        }

        public async Task<ProductViewModel> UpdateProductAsync(ProductViewModel productVm)
        {
            var product = await _context.Products
                .FirstOrDefaultAsync(p => p.ProductId == productVm.ProductId);
            if (product == null)
                throw new InvalidOperationException("Product not found");

            var createdDate = product.CreatedDate;
            var productCode = product.ProductCode;
            _mapper.Map(productVm, product);
            product.CreatedDate = createdDate;
            product.ProductCode = productCode; // Code never changes after creation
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

        // ----- Variant management -----

        public async Task<List<ProductVariantViewModel>> GetVariantsByProductAsync(int productId)
        {
            var variants = await _context.ProductVariants
                .Include(v => v.Product)
                .Include(v => v.AttributeValues).ThenInclude(av => av.AttributeValue).ThenInclude(pav => pav.Attribute)
                .Include(v => v.Inventories)
                .Where(v => v.ProductId == productId && !v.IsDeleted)
                .ToListAsync();

            return _mapper.Map<List<ProductVariantViewModel>>(variants);
        }

        public async Task<ProductVariantViewModel?> GetVariantByIdAsync(int id)
        {
            var variant = await _context.ProductVariants
                .Include(v => v.Product)
                .Include(v => v.AttributeValues).ThenInclude(av => av.AttributeValue).ThenInclude(pav => pav.Attribute)
                .Include(v => v.Inventories)
                .FirstOrDefaultAsync(v => v.ProductVariantId == id);

            return variant != null ? _mapper.Map<ProductVariantViewModel>(variant) : null;
        }

        public async Task<ServiceResult> CreateVariantAsync(ProductVariantViewModel vm)
        {
            var product = await _context.Products.FindAsync(vm.ProductId);
            if (product == null)
                return ServiceResult.Failure("Product not found.");

            var attributeValues = await LoadAttributeValuesAsync(vm.AttributeValueIds);
            if (attributeValues == null)
                return ServiceResult.Failure("Only one value per attribute is allowed.");

            // Duplicate check: another variant of this product with the same value set
            var duplicate = await FindVariantWithSameValuesAsync(vm.ProductId, vm.AttributeValueIds, null);
            if (duplicate != null)
                return ServiceResult.Failure($"A variant with the same attribute values already exists ({duplicate.VariantName}).");

            var variant = new ProductVariant
            {
                ProductId = vm.ProductId,
                Sku = string.IsNullOrWhiteSpace(vm.Sku) ? await GenerateSkuAsync(product) : vm.Sku.Trim(),
                VariantName = ComposeVariantName(attributeValues),
                PurchasePrice = vm.PurchasePrice,
                SellingPrice = vm.SellingPrice,
                ReorderLevel = vm.ReorderLevel,
                IsActive = vm.IsActive,
                CreatedDate = DateTime.UtcNow
            };
            variant.Barcode = string.IsNullOrWhiteSpace(vm.Barcode) ? variant.Sku : vm.Barcode.Trim();

            foreach (var av in attributeValues)
            {
                variant.AttributeValues.Add(new VariantAttributeValue
                {
                    ProductAttributeValueId = av.ProductAttributeValueId,
                    CreatedDate = DateTime.UtcNow
                });
            }

            _context.ProductVariants.Add(variant);
            await _context.SaveChangesAsync();
            return ServiceResult.Success(variant.ProductVariantId);
        }

        public async Task<ServiceResult> UpdateVariantAsync(ProductVariantViewModel vm)
        {
            var variant = await _context.ProductVariants
                .Include(v => v.AttributeValues)
                .FirstOrDefaultAsync(v => v.ProductVariantId == vm.ProductVariantId);
            if (variant == null)
                return ServiceResult.Failure("Variant not found.");

            var attributeValues = await LoadAttributeValuesAsync(vm.AttributeValueIds);
            if (attributeValues == null)
                return ServiceResult.Failure("Only one value per attribute is allowed.");

            var duplicate = await FindVariantWithSameValuesAsync(variant.ProductId, vm.AttributeValueIds, variant.ProductVariantId);
            if (duplicate != null)
                return ServiceResult.Failure($"A variant with the same attribute values already exists ({duplicate.VariantName}).");

            variant.PurchasePrice = vm.PurchasePrice;
            variant.SellingPrice = vm.SellingPrice;
            variant.ReorderLevel = vm.ReorderLevel;
            variant.IsActive = vm.IsActive;
            if (!string.IsNullOrWhiteSpace(vm.Barcode))
                variant.Barcode = vm.Barcode.Trim();
            variant.VariantName = ComposeVariantName(attributeValues);

            // Re-assign attribute values
            _context.VariantAttributeValues.RemoveRange(variant.AttributeValues);
            variant.AttributeValues.Clear();
            foreach (var av in attributeValues)
            {
                variant.AttributeValues.Add(new VariantAttributeValue
                {
                    ProductVariantId = variant.ProductVariantId,
                    ProductAttributeValueId = av.ProductAttributeValueId,
                    CreatedDate = DateTime.UtcNow
                });
            }

            await _context.SaveChangesAsync();
            return ServiceResult.Success(variant.ProductVariantId);
        }

        public async Task<ServiceResult> DeleteVariantAsync(int id)
        {
            var variant = await _context.ProductVariants
                .Include(v => v.Inventories)
                .FirstOrDefaultAsync(v => v.ProductVariantId == id);
            if (variant == null)
                return ServiceResult.Failure("Variant not found.");

            if (variant.Inventories.Any(i => i.Quantity > 0))
                return ServiceResult.Failure("Cannot delete a variant that still has stock.");

            // Soft delete keeps historical transactions intact
            variant.IsDeleted = true;
            variant.IsActive = false;
            await _context.SaveChangesAsync();
            return ServiceResult.Success();
        }

        // Search active variants by product name, variant name, SKU or barcode (for AJAX dropdowns)
        public async Task<List<ProductVariantViewModel>> SearchVariantsAsync(string? term)
        {
            var query = _context.ProductVariants
                .Include(v => v.Product)
                .Include(v => v.Inventories)
                .Where(v => v.IsActive && !v.IsDeleted && v.Product.IsActive);

            if (!string.IsNullOrWhiteSpace(term))
            {
                query = query.Where(v => v.Product.Name.Contains(term)
                                         || v.VariantName.Contains(term)
                                         || v.Sku.Contains(term)
                                         || (v.Barcode != null && v.Barcode.Contains(term)));
            }

            var variants = await query
                .OrderBy(v => v.Product.Name).ThenBy(v => v.VariantName)
                .Take(30)
                .ToListAsync();

            return _mapper.Map<List<ProductVariantViewModel>>(variants);
        }

        public async Task<ProductVariantViewModel?> GetVariantByBarcodeAsync(string code)
        {
            var variant = await _context.ProductVariants
                .Include(v => v.Product)
                .Include(v => v.Inventories)
                .FirstOrDefaultAsync(v => !v.IsDeleted && (v.Barcode == code || v.Sku == code));

            return variant != null ? _mapper.Map<ProductVariantViewModel>(variant) : null;
        }

        // "PRD0001-V3" style SKU based on the product code and variant count
        private async Task<string> GenerateSkuAsync(Product product)
        {
            var count = await _context.ProductVariants.IgnoreQueryFilters()
                .CountAsync(v => v.ProductId == product.ProductId);
            var sku = $"{product.ProductCode}-V{count + 1}";
            while (await _context.ProductVariants.AnyAsync(v => v.Sku == sku))
            {
                count++;
                sku = $"{product.ProductCode}-V{count + 1}";
            }
            return sku;
        }

        // Loads and validates attribute values; returns null when two values share one attribute
        private async Task<List<ProductAttributeValue>?> LoadAttributeValuesAsync(List<int> attributeValueIds)
        {
            var ids = attributeValueIds.Distinct().ToList();
            var values = await _context.ProductAttributeValues
                .Include(v => v.Attribute)
                .Where(v => ids.Contains(v.ProductAttributeValueId))
                .ToListAsync();

            if (values.GroupBy(v => v.ProductAttributeId).Any(g => g.Count() > 1))
                return null;

            return values.OrderBy(v => v.Attribute.Name).ToList();
        }

        // "5ml / Red" from the selected attribute values; "Standard" when none
        private static string ComposeVariantName(List<ProductAttributeValue> values)
        {
            return values.Count == 0 ? "Standard" : string.Join(" / ", values.Select(v => v.Value));
        }

        private async Task<ProductVariant?> FindVariantWithSameValuesAsync(int productId, List<int> attributeValueIds, int? excludeVariantId)
        {
            var ids = attributeValueIds.Distinct().OrderBy(i => i).ToList();
            var variants = await _context.ProductVariants
                .Include(v => v.AttributeValues)
                .Where(v => v.ProductId == productId && !v.IsDeleted
                            && (excludeVariantId == null || v.ProductVariantId != excludeVariantId))
                .ToListAsync();

            return variants.FirstOrDefault(v =>
                v.AttributeValues.Select(av => av.ProductAttributeValueId).OrderBy(i => i).SequenceEqual(ids));
        }
    }
}

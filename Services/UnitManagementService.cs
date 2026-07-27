using IMS.Data;
using IMS.Models;
using Microsoft.EntityFrameworkCore;

namespace IMS.Services
{
    public class UnitManagementService
    {
        private readonly ApplicationDbContext _context;

        public UnitManagementService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<UnitConversion>> GetAllUnitsAsync()
        {
            return await _context.UnitConversions
                .Where(u => u.IsActive)
                .OrderBy(u => u.UnitName)
                .ToListAsync();
        }

        public async Task<IEnumerable<UnitConversion>> GetUnitsByTypeAsync(UnitTypeEnum unitType)
        {
            return await _context.UnitConversions
                .Where(u => u.IsActive && u.UnitType == unitType)
                .OrderBy(u => u.UnitName)
                .ToListAsync();
        }

        public async Task<IEnumerable<UnitConversion>> GetUnitsByContextAsync(UnitUsageContext context)
        {
            return await _context.ProductUnits
                .Where(pu => pu.IsActive && pu.UsageContext == context)
                .Include(pu => pu.UnitConversion)
                .Select(pu => pu.UnitConversion)
                .Distinct()
                .OrderBy(u => u.UnitName)
                .ToListAsync();
        }

        public async Task<IEnumerable<UnitConversion>> GetProductUnitsAsync(int productId, UnitUsageContext context)
        {
            var productUnits = await _context.ProductUnits
                .Where(pu => pu.ProductId == productId && 
                           pu.IsActive && 
                           pu.UsageContext == context)
                .Include(pu => pu.UnitConversion)
                .OrderBy(pu => pu.DisplayOrder)
                .ThenBy(pu => pu.UnitConversion.UnitName)
                .ToListAsync();

            // If no specific units configured for this product, return all units valid for this context
            if (!productUnits.Any())
            {
                return await GetDefaultUnitsForContextAsync(context);
            }

            return productUnits.Select(pu => pu.UnitConversion);
        }

        public async Task<IEnumerable<UnitConversion>> GetDefaultUnitsForContextAsync(UnitUsageContext context)
        {
            return context switch
            {
                UnitUsageContext.Purchase => await _context.UnitConversions
                    .Where(u => u.IsActive && u.CanBuy)
                    .OrderBy(u => u.UnitName)
                    .ToListAsync(),
                UnitUsageContext.Sale => await _context.UnitConversions
                    .Where(u => u.IsActive && u.CanSell)
                    .OrderBy(u => u.UnitName)
                    .ToListAsync(),
                UnitUsageContext.Storage => await _context.UnitConversions
                    .Where(u => u.IsActive && u.CanStore)
                    .OrderBy(u => u.UnitName)
                    .ToListAsync(),
                UnitUsageContext.Production => await _context.UnitConversions
                    .Where(u => u.IsActive && u.CanProduce)
                    .OrderBy(u => u.UnitName)
                    .ToListAsync(),
                _ => new List<UnitConversion>()
            };
        }

        public async Task<UnitConversion?> GetDefaultUnitForProductAsync(int productId, UnitUsageContext context)
        {
            var productUnit = await _context.ProductUnits
                .Where(pu => pu.ProductId == productId && 
                           pu.IsActive && 
                           pu.UsageContext == context && 
                           pu.IsDefault)
                .Include(pu => pu.UnitConversion)
                .FirstOrDefaultAsync();

            if (productUnit != null)
            {
                return productUnit.UnitConversion;
            }

            // Return first available unit for this context
            var units = await GetProductUnitsAsync(productId, context);
            return units.FirstOrDefault();
        }

        public async Task<decimal> ConvertQuantityAsync(decimal quantity, int fromUnitId, int toUnitId)
        {
            var fromUnit = await _context.UnitConversions.FindAsync(fromUnitId);
            var toUnit = await _context.UnitConversions.FindAsync(toUnitId);

            if (fromUnit == null || toUnit == null)
                throw new ArgumentException("Invalid unit conversion");

            // Convert to base unit (KG) first, then to target unit
            var quantityInBaseUnit = quantity * fromUnit.ConversionToKg;
            return quantityInBaseUnit / toUnit.ConversionToKg;
        }

        public async Task AssignUnitsToProductAsync(int productId, List<ProductUnitAssignment> assignments)
        {
            // Remove existing assignments for this product
            var existingAssignments = await _context.ProductUnits
                .Where(pu => pu.ProductId == productId)
                .ToListAsync();
            
            _context.ProductUnits.RemoveRange(existingAssignments);

            // Add new assignments
            foreach (var assignment in assignments)
            {
                var productUnit = new ProductUnit
                {
                    ProductId = productId,
                    UnitConversionId = assignment.UnitConversionId,
                    UsageContext = assignment.UsageContext,
                    IsDefault = assignment.IsDefault,
                    DisplayOrder = assignment.DisplayOrder,
                    CreatedDate = DateTime.UtcNow,
                    CreatedBy = 1 // TODO: Get actual user ID
                };

                _context.ProductUnits.Add(productUnit);
            }

            await _context.SaveChangesAsync();
        }
    }

    public class ProductUnitAssignment
    {
        public int UnitConversionId { get; set; }
        public UnitUsageContext UsageContext { get; set; }
        public bool IsDefault { get; set; }
        public int DisplayOrder { get; set; }
    }
}
using AutoMapper;
using IMS.Data;
using IMS.Models;
using IMS.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace IMS.Services
{
    public class UnitConversionService
    {
        private readonly ApplicationDbContext _context;
        private readonly IMapper _mapper;

        public UnitConversionService(ApplicationDbContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        public async Task<IEnumerable<UnitConversionViewModel>> GetAllUnitConversionsAsync()
        {
            var units = await _context.UnitConversions.ToListAsync();
            return _mapper.Map<IEnumerable<UnitConversionViewModel>>(units);
        }

        public async Task<UnitConversionViewModel?> GetUnitConversionByIdAsync(int id)
        {
            var unit = await _context.UnitConversions.FindAsync(id);
            return unit == null ? null : _mapper.Map<UnitConversionViewModel>(unit);
        }

        public async Task<IEnumerable<UnitConversionViewModel>> GetActiveUnitsAsync()
        {
            var units = await _context.UnitConversions
                .Where(u => u.IsActive)
                .ToListAsync();
            return _mapper.Map<IEnumerable<UnitConversionViewModel>>(units);
        }

        public async Task<IEnumerable<UnitConversionViewModel>> GetBuyableUnitsAsync()
        {
            var units = await _context.UnitConversions
                .Where(u => u.IsActive && u.CanBuy)
                .ToListAsync();
            return _mapper.Map<IEnumerable<UnitConversionViewModel>>(units);
        }

        public async Task<IEnumerable<UnitConversionViewModel>> GetSellableUnitsAsync()
        {
            var units = await _context.UnitConversions
                .Where(u => u.IsActive && u.CanSell)
                .ToListAsync();
            return _mapper.Map<IEnumerable<UnitConversionViewModel>>(units);
        }

        public async Task<UnitConversionViewModel> CreateUnitConversionAsync(UnitConversionViewModel unitVm)
        {
            var unit = _mapper.Map<UnitConversion>(unitVm);
            unit.CreatedDate = DateTime.UtcNow;
            
            _context.UnitConversions.Add(unit);
            await _context.SaveChangesAsync();
            
            return _mapper.Map<UnitConversionViewModel>(unit);
        }

        public async Task<UnitConversionViewModel> UpdateUnitConversionAsync(UnitConversionViewModel unitVm)
        {
            var unit = await _context.UnitConversions.FindAsync(unitVm.UnitConversionId);
            if (unit == null)
                throw new InvalidOperationException("Unit conversion not found");

            _mapper.Map(unitVm, unit);
            await _context.SaveChangesAsync();
            
            return _mapper.Map<UnitConversionViewModel>(unit);
        }

        public async Task<bool> DeleteUnitConversionAsync(int id)
        {
            var unit = await _context.UnitConversions.FindAsync(id);
            if (unit == null) return false;

            _context.UnitConversions.Remove(unit);
            await _context.SaveChangesAsync();
            return true;
        }

        // Conversion methods
        public async Task<decimal> ConvertToKgAsync(decimal quantity, int unitConversionId)
        {
            var unit = await _context.UnitConversions.FindAsync(unitConversionId);
            if (unit == null)
                throw new InvalidOperationException("Unit conversion not found");

            return quantity * unit.ConversionToKg;
        }

        public async Task<decimal> ConvertFromKgAsync(decimal kgQuantity, int unitConversionId)
        {
            var unit = await _context.UnitConversions.FindAsync(unitConversionId);
            if (unit == null)
                throw new InvalidOperationException("Unit conversion not found");

            return kgQuantity / unit.ConversionToKg;
        }

        // Get base unit (KG)
        public async Task<UnitConversionViewModel?> GetBaseUnitAsync()
        {
            var baseUnit = await _context.UnitConversions
                .FirstOrDefaultAsync(u => u.ConversionToKg == 1 && u.IsActive);
            return baseUnit == null ? null : _mapper.Map<UnitConversionViewModel>(baseUnit);
        }
    }
}
using AutoMapper;
using IMS.Data;
using IMS.Models;
using IMS.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace IMS.Services
{
    public class ProductStockService
    {
        private readonly ApplicationDbContext _context;
        private readonly IMapper _mapper;

        public ProductStockService(ApplicationDbContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        public async Task<List<ProductStockViewModel>> GetAllStocksAsync()
        {
            var stocks = await _context.ProductStocks
                .Include(ps => ps.Product)
                .Include(ps => ps.Warehouse)
                .Include(ps => ps.Purchase)
                .Where(ps => ps.IsActive && !ps.IsSoldOut)
                .OrderByDescending(ps => ps.CreatedDate)
                .ToListAsync();

            return _mapper.Map<List<ProductStockViewModel>>(stocks);
        }

        public async Task<List<ProductStockViewModel>> GetStocksByProductAsync(int productId)
        {
            var stocks = await _context.ProductStocks
                .Include(ps => ps.Product)
                .Include(ps => ps.Warehouse)
                .Include(ps => ps.Purchase)
                .Where(ps => ps.ProductId == productId && ps.IsActive && !ps.IsSoldOut)
                .OrderBy(ps => ps.ExpiryDate)
                .ToListAsync();

            return _mapper.Map<List<ProductStockViewModel>>(stocks);
        }

        public async Task<List<ProductStockViewModel>> GetStocksByWarehouseAsync(int warehouseId)
        {
            var stocks = await _context.ProductStocks
                .Include(ps => ps.Product)
                .Include(ps => ps.Warehouse)
                .Include(ps => ps.Purchase)
                .Where(ps => ps.WarehouseId == warehouseId && ps.IsActive && !ps.IsSoldOut)
                .OrderBy(ps => ps.Product.Name)
                .ToListAsync();

            return _mapper.Map<List<ProductStockViewModel>>(stocks);
        }

        public async Task<List<ProductStockViewModel>> GetExpiringStocksAsync(int days = 30)
        {
            var cutoffDate = DateTime.Now.AddDays(days);
            
            var stocks = await _context.ProductStocks
                .Include(ps => ps.Product)
                .Include(ps => ps.Warehouse)
                .Include(ps => ps.Purchase)
                .Where(ps => ps.ExpiryDate.HasValue && 
                           ps.ExpiryDate.Value <= cutoffDate && 
                           ps.ExpiryDate.Value >= DateTime.Now &&
                           ps.IsActive && 
                           !ps.IsSoldOut)
                .OrderBy(ps => ps.ExpiryDate)
                .ToListAsync();

            return _mapper.Map<List<ProductStockViewModel>>(stocks);
        }

        public async Task<ProductStockViewModel?> GetStockByIdAsync(int id)
        {
            var stock = await _context.ProductStocks
                .Include(ps => ps.Product)
                .Include(ps => ps.Warehouse)
                .Include(ps => ps.Purchase)
                .FirstOrDefaultAsync(ps => ps.Id == id);

            return stock != null ? _mapper.Map<ProductStockViewModel>(stock) : null;
        }

        public async Task<ProductStockViewModel> CreateStockAsync(ProductStockViewModel viewModel)
        {
            var stock = _mapper.Map<ProductStock>(viewModel);
            stock.CreatedDate = DateTime.Now;
            
            _context.ProductStocks.Add(stock);
            await _context.SaveChangesAsync();

            return _mapper.Map<ProductStockViewModel>(stock);
        }

        public async Task UpdateStockAsync(ProductStockViewModel viewModel)
        {
            var existingStock = await _context.ProductStocks.FindAsync(viewModel.Id);
            if (existingStock != null)
            {
                _mapper.Map(viewModel, existingStock);
                await _context.SaveChangesAsync();
            }
        }

        public async Task DeleteStockAsync(int id)
        {
            var stock = await _context.ProductStocks.FindAsync(id);
            if (stock != null)
            {
                _context.ProductStocks.Remove(stock);
                await _context.SaveChangesAsync();
            }
        }

        public async Task MarkAsSoldOutAsync(int id)
        {
            var stock = await _context.ProductStocks.FindAsync(id);
            if (stock != null)
            {
                stock.IsSoldOut = true;
                await _context.SaveChangesAsync();
            }
        }
    }
}
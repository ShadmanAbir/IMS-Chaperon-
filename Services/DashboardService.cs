using AutoMapper;
using IMS.Data;
using IMS.Models;
using IMS.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace IMS.Services
{
    public class DashboardService
    {
        private readonly ApplicationDbContext _context;
        private readonly IMapper _mapper;

        public DashboardService(ApplicationDbContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        public async Task<DashboardViewModel> GetDashboardDataAsync()
        {
            var dashboard = new DashboardViewModel
            {
                CustomerCount = await GetCustomerCountAsync(),
                VendorCount = await GetVendorCountAsync(),
                ProductCount = await GetProductCountAsync(),
                WarehouseCount = await GetWarehouseCountAsync(),
                RecentTransactions = await GetRecentTransactionsAsync(),
                InventorySummary = await GetInventorySummaryAsync(),
                TopProducts = await GetTopProductsByValueAsync(),
                LowStockItems = await GetLowStockItemsAsync(),
                InventoryItems = await GetInventoryItemsAsync()
            };

            return dashboard;
        }

        private async Task<int> GetCustomerCountAsync()
        {
            return await _context.Customers.CountAsync(c => !c.IsDeleted);
        }

        private async Task<int> GetVendorCountAsync()
        {
            return await _context.Vendors.CountAsync(v => !v.IsDeleted);
        }

        private async Task<int> GetProductCountAsync()
        {
            return await _context.Products.CountAsync(p => p.IsActive);
        }

        private async Task<int> GetWarehouseCountAsync()
        {
            return await _context.Warehouses.CountAsync(w => w.IsActive);
        }

        private async Task<List<RecentTransactionViewModel>> GetRecentTransactionsAsync()
        {
            var recentTransactions = new List<RecentTransactionViewModel>();

            // Get recent purchases
            var recentPurchases = await _context.PurchaseTransactions
                .Include(p => p.Vendor)
                .OrderByDescending(p => p.PurchaseDate)
                .Take(5)
                .ToListAsync();

            foreach (var purchase in recentPurchases)
            {
                recentTransactions.Add(new RecentTransactionViewModel
                {
                    Type = "Purchase",
                    Code = purchase.PurchaseCode,
                    Date = purchase.PurchaseDate,
                    Amount = purchase.TotalAmount,
                    TypeName = "Purchase",
                    TypeClass = "primary"
                });
            }

            // Get recent sales
            var recentSales = await _context.SaleTransactions
                .Include(s => s.Customer)
                .OrderByDescending(s => s.SaleDate)
                .Take(5)
                .ToListAsync();

            foreach (var sale in recentSales)
            {
                recentTransactions.Add(new RecentTransactionViewModel
                {
                    Type = "Sale",
                    Code = sale.SaleCode,
                    Date = sale.SaleDate,
                    Amount = sale.TotalAmount,
                    TypeName = "Sale",
                    TypeClass = "success"
                });
            }

            // Sort by date and take top 5
            return recentTransactions
                .OrderByDescending(t => t.Date)
                .Take(5)
                .ToList();
        }

        private async Task<InventorySummaryViewModel> GetInventorySummaryAsync()
        {
            var inventories = await _context.Inventories
                .Include(i => i.Product)
                .Where(i => i.IsActive)
                .ToListAsync();

            decimal totalValue = 0;
            int lowStockCount = 0;

            foreach (var inventory in inventories)
            {
                // Calculate approximate value (using price per kg if available)
                decimal itemValue = inventory.QuantityInKg * (inventory.PricePerKg > 0 ? inventory.PricePerKg : 50); // Default $50/kg if no price
                totalValue += itemValue;

                // Check for low stock (less than 100kg)
                if (inventory.QuantityInKg < 100)
                {
                    lowStockCount++;
                }
            }

            return new InventorySummaryViewModel
            {
                TotalInventoryValue = totalValue,
                LowStockCount = lowStockCount
            };
        }

        private async Task<List<TopProductViewModel>> GetTopProductsByValueAsync()
        {
            var inventories = await _context.Inventories
                .Include(i => i.Product)
                .Include(i => i.Warehouse)
                .Where(i => i.IsActive)
                .ToListAsync();

            var productValues = inventories
                .GroupBy(i => new { i.ProductId, i.Product.Name })
                .Select(g => new TopProductViewModel
                {
                    ProductName = g.Key.Name,
                    TotalValue = g.Sum(i => i.QuantityInKg * (i.PricePerKg > 0 ? i.PricePerKg : 50)),
                    TotalQuantity = g.Sum(i => i.QuantityInKg),
                    WarehouseCount = g.Select(i => i.WarehouseId).Distinct().Count()
                })
                .OrderByDescending(p => p.TotalValue)
                .Take(5)
                .ToList();

            return productValues;
        }

        private async Task<int> GetLowStockItemsAsync()
        {
            return await _context.Inventories
                .CountAsync(i => i.IsActive && i.QuantityInKg < 100);
        }

        private async Task<List<InventoryItemViewModel>> GetInventoryItemsAsync()
        {
            var inventories = await _context.Inventories
                .Include(i => i.Product)
                .Include(i => i.Warehouse)
                .Where(i => i.IsActive && !i.IsDeleted)
                .ToListAsync();

            var inventoryItems = inventories.Select(i => new InventoryItemViewModel
            {
                ProductName = i.Product?.Name ?? "Unknown Product",
                WarehouseName = i.Warehouse?.Name ?? "Unknown Warehouse",
                LotNumber = i.LotNumber ?? "N/A",
                QuantityInKg = i.QuantityInKg,
                QuantityInSacks25 = i.QuantityInSacks25,
                QuantityInSacks50 = i.QuantityInSacks50,
                QuantityInTons = i.QuantityInTons,
                LooseSacks = "0", // This would need to be calculated from LooseSack table
                Value = i.QuantityInKg * (i.PricePerKg > 0 ? i.PricePerKg : 50),
                Status = i.QuantityInKg < 100 ? "Low Stock" : "In Stock"
            }).ToList();

            return inventoryItems;
        }
    }

    public class DashboardViewModel
    {
        public int CustomerCount { get; set; }
        public int VendorCount { get; set; }
        public int ProductCount { get; set; }
        public int WarehouseCount { get; set; }
        public List<RecentTransactionViewModel> RecentTransactions { get; set; } = new();
        public InventorySummaryViewModel InventorySummary { get; set; } = new();
        public List<TopProductViewModel> TopProducts { get; set; } = new();
        public int LowStockItems { get; set; }
        public List<InventoryItemViewModel> InventoryItems { get; set; } = new();
    }

    public class InventoryItemViewModel
    {
        public string ProductName { get; set; } = string.Empty;
        public string WarehouseName { get; set; } = string.Empty;
        public string LotNumber { get; set; } = string.Empty;
        public decimal QuantityInKg { get; set; }
        public decimal QuantityInSacks25 { get; set; }
        public decimal QuantityInSacks50 { get; set; }
        public decimal QuantityInTons { get; set; }
        public string LooseSacks { get; set; } = string.Empty;
        public decimal Value { get; set; }
        public string Status { get; set; } = string.Empty;
    }

    public class RecentTransactionViewModel
    {
        public string Type { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public decimal Amount { get; set; }
        public string TypeName { get; set; } = string.Empty;
        public string TypeClass { get; set; } = string.Empty;
    }

    public class InventorySummaryViewModel
    {
        public decimal TotalInventoryValue { get; set; }
        public int LowStockCount { get; set; }
    }

    public class TopProductViewModel
    {
        public string ProductName { get; set; } = string.Empty;
        public decimal TotalValue { get; set; }
        public decimal TotalQuantity { get; set; }
        public int WarehouseCount { get; set; }
    }
}
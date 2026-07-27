using IMS.Data;
using IMS.Models;
using Microsoft.EntityFrameworkCore;

namespace IMS.Services
{
    public class DashboardService
    {
        private readonly ApplicationDbContext _context;

        public DashboardService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<DashboardViewModel> GetDashboardDataAsync()
        {
            var dashboard = new DashboardViewModel
            {
                CustomerCount = await _context.Customers.CountAsync(c => !c.IsDeleted),
                VendorCount = await _context.Vendors.CountAsync(v => !v.IsDeleted),
                ProductCount = await _context.Products.CountAsync(p => p.IsActive && !p.IsDeleted),
                VariantCount = await _context.ProductVariants.CountAsync(v => v.IsActive && !v.IsDeleted),
                WarehouseCount = await _context.Warehouses.CountAsync(w => w.IsActive),
                RecentTransactions = await GetRecentTransactionsAsync(),
                InventorySummary = await GetInventorySummaryAsync(),
                TopProducts = await GetTopProductsByValueAsync(),
                InventoryItems = await GetInventoryItemsAsync()
            };

            dashboard.LowStockItems = dashboard.InventorySummary.LowStockCount;
            return dashboard;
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
            var today = DateTime.Today;
            var in30Days = today.AddDays(30);
            var in90Days = today.AddDays(90);

            // Stock value at variant selling price
            var totalValue = await _context.Inventories
                .Where(i => i.IsActive && !i.IsDeleted)
                .SumAsync(i => (decimal?)(i.Quantity * i.ProductVariant.SellingPrice)) ?? 0;

            var totalPieces = await _context.Inventories
                .Where(i => i.IsActive && !i.IsDeleted)
                .SumAsync(i => (int?)i.Quantity) ?? 0;

            // Variants at or below their reorder level
            var lowStockCount = await _context.ProductVariants
                .Where(v => v.IsActive && !v.IsDeleted)
                .CountAsync(v => v.Inventories.Where(i => i.IsActive && !i.IsDeleted).Sum(i => (int?)i.Quantity) <= v.ReorderLevel);

            // Expiry widgets (pieces still in stock)
            var expiredCount = await _context.Inventories
                .CountAsync(i => i.IsActive && !i.IsDeleted && i.Quantity > 0
                                 && i.Batch.ExpiryDate != null && i.Batch.ExpiryDate < today);

            var expiring30Count = await _context.Inventories
                .CountAsync(i => i.IsActive && !i.IsDeleted && i.Quantity > 0
                                 && i.Batch.ExpiryDate != null && i.Batch.ExpiryDate >= today && i.Batch.ExpiryDate <= in30Days);

            var expiring90Count = await _context.Inventories
                .CountAsync(i => i.IsActive && !i.IsDeleted && i.Quantity > 0
                                 && i.Batch.ExpiryDate != null && i.Batch.ExpiryDate >= today && i.Batch.ExpiryDate <= in90Days);

            return new InventorySummaryViewModel
            {
                TotalInventoryValue = totalValue,
                TotalPieces = totalPieces,
                LowStockCount = lowStockCount,
                ExpiredCount = expiredCount,
                ExpiringIn30DaysCount = expiring30Count,
                ExpiringIn90DaysCount = expiring90Count
            };
        }

        private async Task<List<TopProductViewModel>> GetTopProductsByValueAsync()
        {
            var inventories = await _context.Inventories
                .Include(i => i.ProductVariant).ThenInclude(v => v.Product)
                .Where(i => i.IsActive && !i.IsDeleted)
                .ToListAsync();

            var productValues = inventories
                .GroupBy(i => new { i.ProductVariant.ProductId, i.ProductVariant.Product.Name })
                .Select(g => new TopProductViewModel
                {
                    ProductName = g.Key.Name,
                    TotalValue = g.Sum(i => i.Quantity * i.ProductVariant.SellingPrice),
                    TotalQuantity = g.Sum(i => i.Quantity),
                    WarehouseCount = g.Select(i => i.WarehouseId).Distinct().Count()
                })
                .OrderByDescending(p => p.TotalValue)
                .Take(5)
                .ToList();

            return productValues;
        }

        private async Task<List<InventoryItemViewModel>> GetInventoryItemsAsync()
        {
            var today = DateTime.Today;
            var inventories = await _context.Inventories
                .Include(i => i.ProductVariant).ThenInclude(v => v.Product)
                .Include(i => i.Warehouse)
                .Include(i => i.Batch)
                .Where(i => i.IsActive && !i.IsDeleted)
                .OrderBy(i => i.Batch.ExpiryDate == null)
                .ThenBy(i => i.Batch.ExpiryDate)
                .ToListAsync();

            return inventories.Select(i => new InventoryItemViewModel
            {
                ProductName = i.ProductVariant.Product?.Name ?? "Unknown Product",
                VariantName = i.ProductVariant.VariantName,
                Sku = i.ProductVariant.Sku,
                WarehouseName = i.Warehouse?.Name ?? "Unknown Warehouse",
                BatchNumber = i.Batch?.BatchNumber ?? "N/A",
                ExpiryDate = i.Batch?.ExpiryDate,
                Quantity = i.Quantity,
                Value = i.Quantity * i.ProductVariant.SellingPrice,
                Status = i.Batch?.ExpiryDate != null && i.Batch.ExpiryDate < today
                    ? "Expired"
                    : i.Batch?.ExpiryDate != null && i.Batch.ExpiryDate <= today.AddDays(30)
                        ? "Expiring Soon"
                        : i.Quantity <= i.ProductVariant.ReorderLevel ? "Low Stock" : "In Stock"
            }).ToList();
        }
    }

    public class DashboardViewModel
    {
        public int CustomerCount { get; set; }
        public int VendorCount { get; set; }
        public int ProductCount { get; set; }
        public int VariantCount { get; set; }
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
        public string VariantName { get; set; } = string.Empty;
        public string Sku { get; set; } = string.Empty;
        public string WarehouseName { get; set; } = string.Empty;
        public string BatchNumber { get; set; } = string.Empty;
        public DateTime? ExpiryDate { get; set; }
        public int Quantity { get; set; }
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
        public int TotalPieces { get; set; }
        public int LowStockCount { get; set; }
        public int ExpiredCount { get; set; }
        public int ExpiringIn30DaysCount { get; set; }
        public int ExpiringIn90DaysCount { get; set; }
    }

    public class TopProductViewModel
    {
        public string ProductName { get; set; } = string.Empty;
        public decimal TotalValue { get; set; }
        public decimal TotalQuantity { get; set; }
        public int WarehouseCount { get; set; }
    }
}

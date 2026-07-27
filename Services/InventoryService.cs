using AutoMapper;
using IMS.Data;
using IMS.Models;
using IMS.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace IMS.Services
{
    // One FEFO allocation slice: take Quantity pieces from this batch/inventory row
    public class BatchAllocation
    {
        public int InventoryId { get; set; }
        public int BatchId { get; set; }
        public string BatchNumber { get; set; } = string.Empty;
        public DateTime? ExpiryDate { get; set; }
        public int Quantity { get; set; }
    }

    public class InventoryService
    {
        private readonly ApplicationDbContext _context;
        private readonly IMapper _mapper;

        public InventoryService(ApplicationDbContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        private IQueryable<Inventory> BaseQuery() =>
            _context.Inventories
                .Include(i => i.ProductVariant).ThenInclude(v => v.Product)
                .Include(i => i.Warehouse)
                .Include(i => i.Batch);

        public async Task<List<InventoryViewModel>> GetAllInventoriesAsync()
        {
            var inventories = await BaseQuery()
                .Where(i => i.IsActive)
                .OrderBy(i => i.ProductVariant.Product.Name)
                .ThenBy(i => i.ProductVariant.VariantName)
                .ThenBy(i => i.Batch.ExpiryDate == null)
                .ThenBy(i => i.Batch.ExpiryDate)
                .ToListAsync();

            return _mapper.Map<List<InventoryViewModel>>(inventories);
        }

        public async Task<List<InventoryViewModel>> GetInventoryByVariantAsync(int productVariantId)
        {
            var inventories = await BaseQuery()
                .Where(i => i.ProductVariantId == productVariantId && i.IsActive)
                .OrderBy(i => i.Warehouse.Name)
                .ThenBy(i => i.Batch.ExpiryDate == null)
                .ThenBy(i => i.Batch.ExpiryDate)
                .ToListAsync();

            return _mapper.Map<List<InventoryViewModel>>(inventories);
        }

        // Available stock (qty > 0) for a variant, optionally scoped to a warehouse; FEFO ordered
        public async Task<List<InventoryViewModel>> GetAvailableStockAsync(int productVariantId, int? warehouseId = null)
        {
            var query = BaseQuery()
                .Where(i => i.ProductVariantId == productVariantId && i.IsActive && i.Quantity > 0);

            if (warehouseId.HasValue)
                query = query.Where(i => i.WarehouseId == warehouseId.Value);

            var inventories = await query
                .OrderBy(i => i.Batch.ExpiryDate == null)
                .ThenBy(i => i.Batch.ExpiryDate)
                .ToListAsync();

            return _mapper.Map<List<InventoryViewModel>>(inventories);
        }

        public async Task<List<InventoryViewModel>> GetInventoryByWarehouseAsync(int warehouseId)
        {
            var inventories = await BaseQuery()
                .Where(i => i.WarehouseId == warehouseId && i.IsActive)
                .OrderBy(i => i.ProductVariant.Product.Name)
                .ToListAsync();

            return _mapper.Map<List<InventoryViewModel>>(inventories);
        }

        public async Task<InventoryViewModel?> GetInventoryByIdAsync(int id)
        {
            var inventory = await BaseQuery().FirstOrDefaultAsync(i => i.InventoryId == id);
            return inventory != null ? _mapper.Map<InventoryViewModel>(inventory) : null;
        }

        // Total pieces of a variant available in a warehouse (all batches)
        public async Task<int> GetAvailableQuantityAsync(int productVariantId, int warehouseId)
        {
            return await _context.Inventories
                .Where(i => i.ProductVariantId == productVariantId && i.WarehouseId == warehouseId && i.IsActive)
                .SumAsync(i => i.Quantity);
        }

        // FEFO allocation: earliest expiry first, null expiry last.
        // If preferredBatchId is set, that batch is used exclusively (manual override).
        public async Task<(bool Success, string? Error, List<BatchAllocation> Allocations)> AllocateFefoAsync(
            int productVariantId, int warehouseId, int quantity, int? preferredBatchId = null)
        {
            var query = _context.Inventories
                .Include(i => i.Batch)
                .Where(i => i.ProductVariantId == productVariantId && i.WarehouseId == warehouseId
                            && i.IsActive && i.Quantity > 0);

            if (preferredBatchId.HasValue)
                query = query.Where(i => i.BatchId == preferredBatchId.Value);

            var rows = await query
                .OrderBy(i => i.Batch.ExpiryDate == null)
                .ThenBy(i => i.Batch.ExpiryDate)
                .ToListAsync();

            var allocations = new List<BatchAllocation>();
            var remaining = quantity;

            foreach (var row in rows)
            {
                if (remaining <= 0) break;
                var take = Math.Min(row.Quantity, remaining);
                allocations.Add(new BatchAllocation
                {
                    InventoryId = row.InventoryId,
                    BatchId = row.BatchId,
                    BatchNumber = row.Batch.BatchNumber,
                    ExpiryDate = row.Batch.ExpiryDate,
                    Quantity = take
                });
                remaining -= take;
            }

            if (remaining > 0)
            {
                var available = rows.Sum(r => r.Quantity);
                var scope = preferredBatchId.HasValue ? "selected batch" : "warehouse";
                return (false, $"Insufficient stock in {scope}: requested {quantity}, available {available}.", allocations);
            }

            return (true, null, allocations);
        }

        // Add pieces of a variant batch into a warehouse (creates the row when missing)
        public async Task<Inventory> AddStockAsync(int productVariantId, int warehouseId, int batchId, int quantity)
        {
            var inventory = await _context.Inventories
                .FirstOrDefaultAsync(i => i.ProductVariantId == productVariantId
                                          && i.WarehouseId == warehouseId
                                          && i.BatchId == batchId);

            if (inventory == null)
            {
                inventory = new Inventory
                {
                    ProductVariantId = productVariantId,
                    WarehouseId = warehouseId,
                    BatchId = batchId,
                    Quantity = quantity,
                    CreatedDate = DateTime.Now,
                    IsActive = true
                };
                _context.Inventories.Add(inventory);
            }
            else
            {
                inventory.Quantity += quantity;
                inventory.IsActive = true;
            }

            await _context.SaveChangesAsync();
            return inventory;
        }

        // Remove pieces of a variant batch from a warehouse (fails on insufficient stock)
        public async Task<ServiceResult> RemoveStockAsync(int productVariantId, int warehouseId, int batchId, int quantity)
        {
            var inventory = await _context.Inventories
                .FirstOrDefaultAsync(i => i.ProductVariantId == productVariantId
                                          && i.WarehouseId == warehouseId
                                          && i.BatchId == batchId);

            if (inventory == null || inventory.Quantity < quantity)
            {
                return ServiceResult.Failure($"Insufficient stock: requested {quantity}, available {inventory?.Quantity ?? 0}.");
            }

            inventory.Quantity -= quantity;
            await _context.SaveChangesAsync();
            return ServiceResult.Success();
        }

        // Stock rows whose batch expires within the given days (excludes already expired)
        public async Task<List<InventoryViewModel>> GetExpiringSoonAsync(int days)
        {
            var today = DateTime.Today;
            var limit = today.AddDays(days);
            var inventories = await BaseQuery()
                .Where(i => i.IsActive && i.Quantity > 0 && i.Batch.ExpiryDate != null
                            && i.Batch.ExpiryDate >= today && i.Batch.ExpiryDate <= limit)
                .OrderBy(i => i.Batch.ExpiryDate)
                .ToListAsync();

            return _mapper.Map<List<InventoryViewModel>>(inventories);
        }

        // Stock rows whose batch has already expired
        public async Task<List<InventoryViewModel>> GetExpiredStockAsync()
        {
            var today = DateTime.Today;
            var inventories = await BaseQuery()
                .Where(i => i.IsActive && i.Quantity > 0 && i.Batch.ExpiryDate != null && i.Batch.ExpiryDate < today)
                .OrderBy(i => i.Batch.ExpiryDate)
                .ToListAsync();

            return _mapper.Map<List<InventoryViewModel>>(inventories);
        }

        // Variants whose total stock across warehouses is at or below their reorder level
        public async Task<List<ProductVariantViewModel>> GetLowStockVariantsAsync()
        {
            var variants = await _context.ProductVariants
                .Include(v => v.Product)
                .Include(v => v.Inventories)
                .Where(v => v.IsActive && v.Inventories.Where(i => i.IsActive).Sum(i => i.Quantity) <= v.ReorderLevel)
                .OrderBy(v => v.Product.Name)
                .ToListAsync();

            return _mapper.Map<List<ProductVariantViewModel>>(variants);
        }

        public async Task<ServiceResult> ProcessInventoryAdjustmentAsync(AdjustmentViewModel model, string adjustedBy)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var inventory = await BaseQuery().FirstOrDefaultAsync(i => i.InventoryId == model.InventoryId);
                if (inventory == null)
                {
                    return ServiceResult.Failure("Inventory record not found.");
                }

                if (model.QuantityChange == 0)
                {
                    return ServiceResult.Failure("Quantity change cannot be zero.");
                }

                var originalQuantity = inventory.Quantity;
                var newQuantity = originalQuantity + model.QuantityChange;
                if (newQuantity < 0)
                {
                    return ServiceResult.Failure($"Adjustment would result in negative stock (current {originalQuantity}, change {model.QuantityChange}).");
                }

                inventory.Quantity = newQuantity;

                var adjustment = new InventoryAdjustment
                {
                    ProductVariantId = inventory.ProductVariantId,
                    BatchId = inventory.BatchId,
                    WarehouseId = inventory.WarehouseId,
                    Type = model.Type,
                    Reason = model.Reason,
                    Description = model.Description,
                    OriginalQuantity = originalQuantity,
                    QuantityChange = model.QuantityChange,
                    AdjustedBy = adjustedBy,
                    AdjustmentDate = DateTime.Now,
                    CreatedDate = DateTime.Now
                };
                _context.InventoryAdjustments.Add(adjustment);

                // Audit stock movement
                _context.InventoryTransactions.Add(new InventoryTransaction
                {
                    ProductVariantId = inventory.ProductVariantId,
                    BatchId = inventory.BatchId,
                    WarehouseId = inventory.WarehouseId,
                    Type = model.QuantityChange > 0 ? TransactionType.In : TransactionType.Out,
                    Quantity = Math.Abs(model.QuantityChange),
                    Description = $"Adjustment ({model.Type}): {model.Description}",
                    TransactionDate = DateTime.Now,
                    CreatedDate = DateTime.Now
                });

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return ServiceResult.Success();
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return ServiceResult.Failure($"Error processing adjustment: {ex.Message}");
            }
        }
    }
}

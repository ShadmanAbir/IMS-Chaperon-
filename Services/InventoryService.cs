using AutoMapper;
using IMS.Data;
using IMS.Models;
using IMS.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace IMS.Services
{
    public class InventoryService
    {
        private readonly ApplicationDbContext _context;
        private readonly IMapper _mapper;

        public InventoryService(ApplicationDbContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        public async Task<List<InventoryViewModel>> GetAllInventoriesAsync()
        {
            var inventories = await _context.Inventories
                .Include(i => i.Product)
                .Include(i => i.Warehouse)
                .Where(i => i.IsActive)
                .OrderBy(i => i.Product.Name)
                .ToListAsync();

            return _mapper.Map<List<InventoryViewModel>>(inventories);
        }

        public async Task<List<InventoryViewModel>> GetInventoryByProductAsync(int productId)
        {
            var inventories = await _context.Inventories
                .Include(i => i.Product)
                .Include(i => i.Warehouse)
                .Where(i => i.ProductId == productId && i.IsActive)
                .OrderBy(i => i.Warehouse.Name)
                .ToListAsync();

            return _mapper.Map<List<InventoryViewModel>>(inventories);
        }

        // Get available stock for a product across all warehouses
        public async Task<List<InventoryViewModel>> GetAvailableStockByProductAsync(int productId)
        {
            var inventories = await _context.Inventories
                .Include(i => i.Product)
                .Include(i => i.Warehouse)
                .Where(i => i.ProductId == productId && i.IsActive && 
                    (i.QuantityInKg > 0 || i.QuantityInSacks25 > 0 || i.QuantityInSacks50 > 0 || i.QuantityInTons > 0))
                .OrderBy(i => i.Warehouse.Name)
                .ToListAsync();

            return _mapper.Map<List<InventoryViewModel>>(inventories);
        }

        public async Task<List<InventoryViewModel>> GetInventoryByWarehouseAsync(int warehouseId)
        {
            var inventories = await _context.Inventories
                .Include(i => i.Product)
                .Include(i => i.Warehouse)
                .Where(i => i.WarehouseId == warehouseId && i.IsActive)
                .OrderBy(i => i.Product.Name)
                .ToListAsync();

            return _mapper.Map<List<InventoryViewModel>>(inventories);
        }

        public async Task<InventoryViewModel?> GetInventoryByIdAsync(int id)
        {
            var inventory = await _context.Inventories
                .Include(i => i.Product)
                .Include(i => i.Warehouse)
                .FirstOrDefaultAsync(i => i.InventoryId == id);

            return inventory != null ? _mapper.Map<InventoryViewModel>(inventory) : null;
        }

        public async Task<InventoryViewModel?> GetInventoryByProductAndWarehouseAsync(int productId, int warehouseId)
        {
            var inventory = await _context.Inventories
                .Include(i => i.Product)
                .Include(i => i.Warehouse)
                .FirstOrDefaultAsync(i => i.ProductId == productId && i.WarehouseId == warehouseId);

            return inventory != null ? _mapper.Map<InventoryViewModel>(inventory) : null;
        }

        public async Task<InventoryViewModel> CreateInventoryAsync(InventoryViewModel viewModel)
        {
            var inventory = _mapper.Map<Inventory>(viewModel);
            inventory.CreatedDate = DateTime.Now;
            
            _context.Inventories.Add(inventory);
            await _context.SaveChangesAsync();

            return _mapper.Map<InventoryViewModel>(inventory);
        }

        public async Task UpdateInventoryAsync(InventoryViewModel viewModel)
        {
            var existingInventory = await _context.Inventories.FindAsync(viewModel.InventoryId);
            if (existingInventory != null)
            {
                _mapper.Map(viewModel, existingInventory);
                await _context.SaveChangesAsync();
            }
        }

        public async Task DeleteInventoryAsync(int id)
        {
            var inventory = await _context.Inventories.FindAsync(id);
            if (inventory != null)
            {
                _context.Inventories.Remove(inventory);
                await _context.SaveChangesAsync();
            }
        }

        // Helper method to update inventory quantities
        public async Task UpdateInventoryQuantitiesAsync(int productId, int warehouseId, decimal kgChange, 
            decimal sack25Change, decimal sack50Change, decimal tonChange, int looseSackChange = 0)
        {
            var inventory = await _context.Inventories
                .FirstOrDefaultAsync(i => i.ProductId == productId && i.WarehouseId == warehouseId);

            if (inventory != null)
            {
                inventory.QuantityInKg += kgChange;
                inventory.QuantityInSacks25 += sack25Change;
                inventory.QuantityInSacks50 += sack50Change;
                inventory.QuantityInTons += tonChange;
                inventory.LooseSacks += looseSackChange;
                
                // Ensure quantities don't go negative
                inventory.QuantityInKg = Math.Max(0, inventory.QuantityInKg);
                inventory.QuantityInSacks25 = Math.Max(0, inventory.QuantityInSacks25);
                inventory.QuantityInSacks50 = Math.Max(0, inventory.QuantityInSacks50);
                inventory.QuantityInTons = Math.Max(0, inventory.QuantityInTons);
                inventory.LooseSacks = Math.Max(0, inventory.LooseSacks);

                await _context.SaveChangesAsync();
            }
            else
            {
                // Create new inventory record if it doesn't exist
                var newInventory = new Inventory
                {
                    ProductId = productId,
                    WarehouseId = warehouseId,
                    QuantityInKg = Math.Max(0, kgChange),
                    QuantityInSacks25 = Math.Max(0, sack25Change),
                    QuantityInSacks50 = Math.Max(0, sack50Change),
                    QuantityInTons = Math.Max(0, tonChange),
                    LooseSacks = Math.Max(0, looseSackChange),
                    CreatedDate = DateTime.Now,
                    IsActive = true
                };
                _context.Inventories.Add(newInventory);
                await _context.SaveChangesAsync();
            }
        }

        public async Task<ServiceResult> ProcessInventoryAdjustmentAsync(AdjustmentViewModel model)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var inventory = await _context.Inventories
                    .Include(i => i.Product)
                    .FirstOrDefaultAsync(i => i.InventoryId == model.InventoryId);

                if (inventory == null)
                {
                    return ServiceResult.Failure("Inventory record not found.");
                }

                // Store original quantities
                var originalKg = inventory.QuantityInKg;
                var originalSacks25 = inventory.QuantityInSacks25;
                var originalSacks50 = inventory.QuantityInSacks50;
                var originalTons = inventory.QuantityInTons;
                var originalLooseSacks = inventory.LooseSacks;

                // Apply adjustments
                inventory.QuantityInKg += model.AdjustedQuantityInKg;
                inventory.QuantityInSacks25 += model.AdjustedQuantityInSacks25;
                inventory.QuantityInSacks50 += model.AdjustedQuantityInSacks50;
                inventory.QuantityInTons += model.AdjustedQuantityInTons;
                inventory.LooseSacks += model.AdjustedLooseSacks;

                // Ensure quantities don't go negative
                if (inventory.QuantityInKg < 0 || inventory.QuantityInSacks25 < 0 || 
                    inventory.QuantityInSacks50 < 0 || inventory.QuantityInTons < 0 || inventory.LooseSacks < 0)
                {
                    return ServiceResult.Failure("Adjustment would result in negative inventory quantities.");
                }

                // Create adjustment record
                var adjustment = new InventoryAdjustment
                {
                    InventoryId = inventory.InventoryId,
                    Type = model.Type,
                    Reason = model.Reason,
                    Description = model.Description,
                    OriginalQuantityInKg = originalKg,
                    OriginalQuantityInSacks25 = originalSacks25,
                    OriginalQuantityInSacks50 = originalSacks50,
                    OriginalQuantityInTons = originalTons,
                    OriginalLooseSacks = originalLooseSacks,
                    AdjustedQuantityInKg = model.AdjustedQuantityInKg,
                    AdjustedQuantityInSacks25 = model.AdjustedQuantityInSacks25,
                    AdjustedQuantityInSacks50 = model.AdjustedQuantityInSacks50,
                    AdjustedQuantityInTons = model.AdjustedQuantityInTons,
                    AdjustedLooseSacks = model.AdjustedLooseSacks,
                    TargetWarehouseId = model.TargetWarehouseId,
                    AdjustedBy = "System", // In real implementation, get current user
                    AdjustmentDate = DateTime.Now
                };

                // Handle transfers between warehouses
                if (model.Type == AdjustmentType.Transfer && model.TargetWarehouseId.HasValue)
                {
                    var targetInventory = await _context.Inventories
                        .FirstOrDefaultAsync(i => i.ProductId == inventory.ProductId && 
                                                i.WarehouseId == model.TargetWarehouseId.Value);

                    if (targetInventory != null)
                    {
                        // Add quantities to target warehouse
                        targetInventory.QuantityInKg += Math.Abs(model.AdjustedQuantityInKg);
                        targetInventory.QuantityInSacks25 += Math.Abs(model.AdjustedQuantityInSacks25);
                        targetInventory.QuantityInSacks50 += Math.Abs(model.AdjustedQuantityInSacks50);
                        targetInventory.QuantityInTons += Math.Abs(model.AdjustedQuantityInTons);
                        targetInventory.LooseSacks += Math.Abs(model.AdjustedLooseSacks);
                    }
                    else
                    {
                        // Create new inventory in target warehouse
                        targetInventory = new Inventory
                        {
                            ProductId = inventory.ProductId,
                            WarehouseId = model.TargetWarehouseId.Value,
                            QuantityInKg = Math.Abs(model.AdjustedQuantityInKg),
                            QuantityInSacks25 = Math.Abs(model.AdjustedQuantityInSacks25),
                            QuantityInSacks50 = Math.Abs(model.AdjustedQuantityInSacks50),
                            QuantityInTons = Math.Abs(model.AdjustedQuantityInTons),
                            LooseSacks = Math.Abs(model.AdjustedLooseSacks),
                            CreatedDate = DateTime.Now,
                            IsActive = true
                        };
                        _context.Inventories.Add(targetInventory);
                    }
                                        
                    adjustment.NewLooseSackId = targetInventory.InventoryId;
                }

                // Handle loose sack creation
                if (model.Type == AdjustmentType.LooseSackCreation)
                {
                    var looseSack = new LooseSack
                    {
                        ProductId = inventory.ProductId,
                        WarehouseId = inventory.WarehouseId,
                        CurrentLooseKg = Math.Abs(model.AdjustedQuantityInKg),
                        CreatedDate = DateTime.Now
                    };
                    _context.LooseSacks.Add(looseSack);
                    await _context.SaveChangesAsync();
                    adjustment.NewLooseSackId = looseSack.LooseSackId;
                }

                _context.InventoryAdjustments.Add(adjustment);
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
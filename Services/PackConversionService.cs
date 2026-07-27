using AutoMapper;
using IMS.Data;
using IMS.Models;
using IMS.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace IMS.Services
{
    public class PackConversionService
    {
        private readonly ApplicationDbContext _context;
        private readonly IMapper _mapper;
        private readonly InventoryService _inventoryService;

        public PackConversionService(ApplicationDbContext context, IMapper mapper, InventoryService inventoryService)
        {
            _context = context;
            _mapper = mapper;
            _inventoryService = inventoryService;
        }

        // ----- Rule CRUD -----

        public async Task<List<PackConversionViewModel>> GetAllRulesAsync()
        {
            var rules = await _context.PackConversions
                .Include(pc => pc.Product)
                .Include(pc => pc.FromVariant)
                .Include(pc => pc.ToVariant)
                .Where(pc => !pc.IsDeleted)
                .OrderBy(pc => pc.Product.Name)
                .ToListAsync();

            return _mapper.Map<List<PackConversionViewModel>>(rules);
        }

        public async Task<PackConversionViewModel?> GetRuleByIdAsync(int id)
        {
            var rule = await _context.PackConversions
                .Include(pc => pc.Product)
                .Include(pc => pc.FromVariant)
                .Include(pc => pc.ToVariant)
                .FirstOrDefaultAsync(pc => pc.PackConversionId == id);

            return rule != null ? _mapper.Map<PackConversionViewModel>(rule) : null;
        }

        public async Task<ServiceResult> CreateRuleAsync(PackConversionViewModel vm)
        {
            var validation = await ValidateRuleAsync(vm);
            if (!validation.IsSuccess) return validation;

            var rule = _mapper.Map<PackConversion>(vm);
            rule.CreatedDate = DateTime.UtcNow;
            _context.PackConversions.Add(rule);
            await _context.SaveChangesAsync();
            return ServiceResult.Success(rule.PackConversionId);
        }

        public async Task<ServiceResult> UpdateRuleAsync(PackConversionViewModel vm)
        {
            var rule = await _context.PackConversions.FindAsync(vm.PackConversionId);
            if (rule == null) return ServiceResult.Failure("Conversion rule not found.");

            var validation = await ValidateRuleAsync(vm);
            if (!validation.IsSuccess) return validation;

            rule.ProductId = vm.ProductId;
            rule.FromVariantId = vm.FromVariantId;
            rule.FromQuantity = vm.FromQuantity;
            rule.ToVariantId = vm.ToVariantId;
            rule.ToQuantity = vm.ToQuantity;
            rule.IsActive = vm.IsActive;
            await _context.SaveChangesAsync();
            return ServiceResult.Success();
        }

        public async Task<ServiceResult> DeleteRuleAsync(int id)
        {
            var rule = await _context.PackConversions.FindAsync(id);
            if (rule == null) return ServiceResult.Failure("Conversion rule not found.");

            // Soft delete keeps repack history readable
            rule.IsDeleted = true;
            rule.IsActive = false;
            await _context.SaveChangesAsync();
            return ServiceResult.Success();
        }

        private async Task<ServiceResult> ValidateRuleAsync(PackConversionViewModel vm)
        {
            if (vm.FromVariantId == vm.ToVariantId)
                return ServiceResult.Failure("From and To variants must be different.");
            if (vm.FromQuantity < 1 || vm.ToQuantity < 1)
                return ServiceResult.Failure("Quantities must be at least 1.");

            var variants = await _context.ProductVariants
                .Where(v => v.ProductVariantId == vm.FromVariantId || v.ProductVariantId == vm.ToVariantId)
                .ToListAsync();

            if (variants.Count != 2)
                return ServiceResult.Failure("Variant not found.");
            if (variants.Any(v => v.ProductId != vm.ProductId))
                return ServiceResult.Failure("Both variants must belong to the selected product.");

            return ServiceResult.Success();
        }

        // ----- Repack execution -----

        // Executes a repack: consumes multiplier x sourceQty pieces of the source variant from the
        // chosen batch and produces multiplier x targetQty pieces of the target variant in a batch
        // inheriting the source batch number and expiry.
        public async Task<ServiceResult> ExecuteRepackAsync(RepackViewModel vm)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var rule = await _context.PackConversions
                    .Include(pc => pc.FromVariant)
                    .Include(pc => pc.ToVariant)
                    .FirstOrDefaultAsync(pc => pc.PackConversionId == vm.PackConversionId && pc.IsActive && !pc.IsDeleted);

                if (rule == null)
                    return ServiceResult.Failure("Conversion rule not found or inactive.");

                // Direction: forward consumes FromVariant, reverse consumes ToVariant
                var sourceVariant = vm.Reverse ? rule.ToVariant : rule.FromVariant;
                var targetVariant = vm.Reverse ? rule.FromVariant : rule.ToVariant;
                var sourcePerApply = vm.Reverse ? rule.ToQuantity : rule.FromQuantity;
                var targetPerApply = vm.Reverse ? rule.FromQuantity : rule.ToQuantity;

                var consumeQty = sourcePerApply * vm.Multiplier;
                var produceQty = targetPerApply * vm.Multiplier;

                var sourceBatch = await _context.Batches
                    .FirstOrDefaultAsync(b => b.BatchId == vm.SourceBatchId && b.ProductVariantId == sourceVariant.ProductVariantId);
                if (sourceBatch == null)
                    return ServiceResult.Failure("Source batch not found for the source variant.");

                // Check and consume source stock
                var removeResult = await _inventoryService.RemoveStockAsync(
                    sourceVariant.ProductVariantId, vm.WarehouseId, sourceBatch.BatchId, consumeQty);
                if (!removeResult.IsSuccess)
                    return removeResult;

                // Output batch inherits number/expiry from the source batch
                var targetBatch = await _context.Batches
                    .FirstOrDefaultAsync(b => b.ProductVariantId == targetVariant.ProductVariantId
                                              && b.BatchNumber == sourceBatch.BatchNumber);
                if (targetBatch == null)
                {
                    targetBatch = new Batch
                    {
                        ProductVariantId = targetVariant.ProductVariantId,
                        BatchNumber = sourceBatch.BatchNumber,
                        ExpiryDate = sourceBatch.ExpiryDate,
                        ManufactureDate = sourceBatch.ManufactureDate,
                        IsActive = true,
                        CreatedDate = DateTime.UtcNow
                    };
                    _context.Batches.Add(targetBatch);
                    await _context.SaveChangesAsync();
                }

                await _inventoryService.AddStockAsync(
                    targetVariant.ProductVariantId, vm.WarehouseId, targetBatch.BatchId, produceQty);

                // Audit: repack record + stock movement log
                _context.RepackOperations.Add(new RepackOperation
                {
                    PackConversionId = rule.PackConversionId,
                    WarehouseId = vm.WarehouseId,
                    FromBatchId = sourceBatch.BatchId,
                    FromQuantity = consumeQty,
                    ToBatchId = targetBatch.BatchId,
                    ToQuantity = produceQty,
                    Notes = vm.Notes,
                    OperationDate = DateTime.Now,
                    CreatedDate = DateTime.UtcNow
                });

                _context.InventoryTransactions.Add(new InventoryTransaction
                {
                    ProductVariantId = sourceVariant.ProductVariantId,
                    BatchId = sourceBatch.BatchId,
                    WarehouseId = vm.WarehouseId,
                    Type = TransactionType.Out,
                    Quantity = consumeQty,
                    Description = $"Repack: {consumeQty} x {sourceVariant.VariantName} -> {produceQty} x {targetVariant.VariantName}",
                    TransactionDate = DateTime.UtcNow,
                    CreatedDate = DateTime.UtcNow
                });

                _context.InventoryTransactions.Add(new InventoryTransaction
                {
                    ProductVariantId = targetVariant.ProductVariantId,
                    BatchId = targetBatch.BatchId,
                    WarehouseId = vm.WarehouseId,
                    Type = TransactionType.In,
                    Quantity = produceQty,
                    Description = $"Repack: {consumeQty} x {sourceVariant.VariantName} -> {produceQty} x {targetVariant.VariantName}",
                    TransactionDate = DateTime.UtcNow,
                    CreatedDate = DateTime.UtcNow
                });

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
                return ServiceResult.Success();
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return ServiceResult.Failure($"Error executing repack: {ex.Message}");
            }
        }

        public async Task<List<RepackHistoryViewModel>> GetRepackHistoryAsync()
        {
            var operations = await _context.RepackOperations
                .Include(r => r.PackConversion).ThenInclude(pc => pc.Product)
                .Include(r => r.PackConversion).ThenInclude(pc => pc.FromVariant)
                .Include(r => r.PackConversion).ThenInclude(pc => pc.ToVariant)
                .Include(r => r.Warehouse)
                .Include(r => r.FromBatch).ThenInclude(b => b.ProductVariant)
                .Include(r => r.ToBatch).ThenInclude(b => b.ProductVariant)
                .OrderByDescending(r => r.OperationDate)
                .Take(100)
                .ToListAsync();

            return operations.Select(r => new RepackHistoryViewModel
            {
                RepackOperationId = r.RepackOperationId,
                ProductName = r.PackConversion.Product.Name,
                FromVariantName = r.FromBatch.ProductVariant.VariantName,
                FromQuantity = r.FromQuantity,
                ToVariantName = r.ToBatch.ProductVariant.VariantName,
                ToQuantity = r.ToQuantity,
                WarehouseName = r.Warehouse.Name,
                BatchNumber = r.FromBatch.BatchNumber,
                Notes = r.Notes,
                OperationDate = r.OperationDate
            }).ToList();
        }
    }
}

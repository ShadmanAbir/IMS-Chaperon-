using IMS.Data;
using IMS.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IMS.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class LooseSackController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public LooseSackController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: api/LooseSack
        [HttpGet]
        public async Task<ActionResult<IEnumerable<LooseSack>>> GetLooseSacks()
        {
            return await _context.LooseSacks
                .Include(ls => ls.Product)
                .Include(ls => ls.Warehouse)
                .ToListAsync();
        }

        // GET: api/LooseSack/active
        [HttpGet("active")]
        public async Task<ActionResult<IEnumerable<LooseSack>>> GetActiveLooseSacks()
        {
            return await _context.LooseSacks
                .Include(ls => ls.Product)
                .Include(ls => ls.Warehouse)
                .Where(ls => ls.Status == LooseSackStatus.Active && ls.CurrentLooseKg > 0)
                .ToListAsync();
        }

        // GET: api/LooseSack/tracking
        [HttpGet("tracking")]
        public async Task<ActionResult<IEnumerable<object>>> GetLooseSackTracking()
        {
            var looseSacks = await _context.LooseSacks
                .Include(ls => ls.Product)
                .Include(ls => ls.Warehouse)
                .Where(ls => ls.Status == LooseSackStatus.Active && ls.CurrentLooseKg > 0)
                .Select(ls => new
                {
                    ls.LooseSackId,
                    ProductName = ls.Product.Name,
                    WarehouseName = ls.Warehouse.Name,
                    ls.OriginalSackType,
                    ls.InitialLooseKg,
                    ls.CurrentLooseKg,
                    ls.SoldKg,
                    ls.TimesSold,
                    ls.LastSoldDate,
                    RemainingPercentage = (ls.CurrentLooseKg / ls.InitialLooseKg) * 100
                })
                .ToListAsync();

            return Ok(looseSacks);
        }

        // GET: api/LooseSack/product/{productId}
        [HttpGet("product/{productId}")]
        public async Task<ActionResult<IEnumerable<LooseSack>>> GetLooseSacksByProduct(int productId)
        {
            return await _context.LooseSacks
                .Include(ls => ls.Product)
                .Include(ls => ls.Warehouse)
                .Where(ls => ls.ProductId == productId)
                .ToListAsync();
        }

        // POST: api/LooseSack/create
        [HttpPost("create")]
        public async Task<ActionResult<LooseSack>> CreateLooseSack(LooseSackCreateDto dto)
        {
            try
            {
                // Check if there's enough inventory in regular stock
                var product = await _context.Products.FindAsync(dto.ProductId);
                if (product == null)
                    return BadRequest("Product not found");

                // Check inventory from the Inventory table
                var inventory = await _context.Inventories
                    .FirstOrDefaultAsync(i => i.ProductId == dto.ProductId && i.WarehouseId == dto.WarehouseId);
                
                if (inventory == null)
                    return BadRequest("No inventory found for this product in the specified warehouse");

                var sackWeight = (int)dto.SackType;
                if (inventory.QuantityInKg < sackWeight)
                    return BadRequest($"Insufficient inventory. Available: {inventory.QuantityInKg}kg, Required: {sackWeight}kg");

                var looseSack = new LooseSack
                {
                    ProductId = dto.ProductId,
                    WarehouseId = dto.WarehouseId,
                    OriginalSackId = 0,
                    OriginalSackType = dto.SackType,
                    CurrentLooseKg = sackWeight,
                    OriginalSackWeightKg = sackWeight,
                    Status = LooseSackStatus.Active,
                    CreatedDate = DateTime.UtcNow
                };

                _context.LooseSacks.Add(looseSack);
                await _context.SaveChangesAsync();

                // Reduce inventory in the Inventory table
                inventory.QuantityInKg -= sackWeight;
                inventory.QuantityInSacks25 = inventory.QuantityInKg / 25; // Standard conversion
                inventory.QuantityInSacks50 = inventory.QuantityInKg / 50; // Standard conversion
                inventory.QuantityInTons = inventory.QuantityInKg / 1000; // Standard conversion

                await _context.SaveChangesAsync();

                return CreatedAtAction(nameof(GetLooseSacks), new { id = looseSack.LooseSackId }, looseSack);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error creating loose sack: {ex.Message}");
            }
        }

        // POST: api/LooseSack/sell
        [HttpPost("sell")]
        public async Task<ActionResult<SaleResultDto>> SellFromLooseSack(LooseSackSaleDto dto)
        {
            try
            {
                // Get available loose sacks for this product
                var looseSacks = await _context.LooseSacks
                    .Where(ls => ls.ProductId == dto.ProductId && 
                               ls.Status == LooseSackStatus.Active && 
                               ls.CurrentLooseKg > 0)
                    .OrderBy(ls => ls.CreatedDate)
                    .ToListAsync();

                if (!looseSacks.Any())
                    return BadRequest("No active loose sacks available for this product");

                decimal remainingQuantity = dto.QuantityInKg;
                var usedSacks = new List<LooseSack>();

                foreach (var looseSack in looseSacks)
                {
                    if (remainingQuantity <= 0) break;

                    var originalCurrentKg = looseSack.CurrentLooseKg;
                    
                    if (looseSack.CurrentLooseKg >= remainingQuantity)
                    {
                        // This sack can fulfill the remaining quantity
                        looseSack.CurrentLooseKg -= remainingQuantity;
                        remainingQuantity = 0;
                    }
                    else
                    {
                        // Use up this entire sack
                        remainingQuantity -= looseSack.CurrentLooseKg;
                        looseSack.CurrentLooseKg = 0;
                        looseSack.Status = LooseSackStatus.Consumed;
                        looseSack.ConsumedDate = DateTime.UtcNow;
                    }

                    usedSacks.Add(new LooseSack 
                    { 
                        LooseSackId = looseSack.LooseSackId,
                        CurrentLooseKg = originalCurrentKg - looseSack.CurrentLooseKg
                    });

                    _context.LooseSacks.Update(looseSack);
                }

                if (remainingQuantity > 0)
                {
                    return BadRequest($"Insufficient loose sack inventory. Still need {remainingQuantity}kg");
                }

                await _context.SaveChangesAsync();

                return Ok(new SaleResultDto
                {
                    Success = true,
                    Message = "Sale from loose sacks completed successfully",
                    UsedSacks = usedSacks,
                    TotalQuantitySold = dto.QuantityInKg
                });
            }
            catch (Exception ex)
            {
                return BadRequest($"Error selling from loose sacks: {ex.Message}");
            }
        }
    }

    // DTOs for API operations
    public class LooseSackCreateDto
    {
        public int ProductId { get; set; }
        public int WarehouseId { get; set; }
        public SackType SackType { get; set; }
    }

    public class LooseSackSaleDto
    {
        public int ProductId { get; set; }
        public decimal QuantityInKg { get; set; }
    }

    public class SaleResultDto
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public List<LooseSack> UsedSacks { get; set; } = new();
        public decimal TotalQuantitySold { get; set; }
    }
}
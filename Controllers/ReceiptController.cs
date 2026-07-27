using IMS.Data;
using IMS.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IMS.Controllers
{
    public class ReceiptController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ReceiptController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Receipt/Sale/5
        public async Task<IActionResult> Sale(int id)
        {
            var sale = await _context.SaleTransactions
                .Include(s => s.Customer)
                .Include(s => s.TransactionItems)
                    .ThenInclude(ti => ti.ProductVariant)
                        .ThenInclude(v => v.Product)
                .Include(s => s.TransactionItems)
                    .ThenInclude(ti => ti.Batch)
                .Include(s => s.TransactionItems)
                    .ThenInclude(ti => ti.Warehouse)
                .FirstOrDefaultAsync(s => s.SaleId == id);

            if (sale == null)
            {
                return NotFound();
            }

            // Mark receipt as printed
            sale.ReceiptPrinted = true;
            sale.ReceiptPrintedDate = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return View(sale);
        }

        // GET: Receipt/Purchase/5
        public async Task<IActionResult> Purchase(int id)
        {
            var purchase = await _context.PurchaseTransactions
                .Include(p => p.Vendor)
                .Include(p => p.TransactionItems)
                    .ThenInclude(ti => ti.ProductVariant)
                        .ThenInclude(v => v.Product)
                .Include(p => p.TransactionItems)
                    .ThenInclude(ti => ti.Batch)
                .Include(p => p.TransactionItems)
                    .ThenInclude(ti => ti.Warehouse)
                .FirstOrDefaultAsync(p => p.PurchaseId == id);

            if (purchase == null)
            {
                return NotFound();
            }

            return View(purchase);
        }
    }
}
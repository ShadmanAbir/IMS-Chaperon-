using IMS.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace IMS.Data
{
    public class ApplicationDbContext : IdentityDbContext
    {
        private readonly DbContextOptions<ApplicationDbContext>? _options;

        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
            _options = options;
        }
        public DbSet<Customer> Customers { get; set; }
        public DbSet<Vendor> Vendors { get; set; }
        public DbSet<Warehouse> Warehouses { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<UnitConversion> UnitConversions { get; set; }
        public DbSet<ProductUnit> ProductUnits { get; set; }
        public DbSet<InventoryTransaction> InventoryTransactions { get; set; }
        public DbSet<PurchaseTransaction> PurchaseTransactions { get; set; }
        public DbSet<SaleTransaction> SaleTransactions { get; set; }
        public DbSet<TransactionItem> TransactionItems { get; set; }
        public DbSet<JournalEntry> JournalEntries { get; set; }
        public DbSet<JournalEntryItem> JournalEntryItems { get; set; }
        public DbSet<LooseSack> LooseSacks { get; set; }
        public DbSet<ProductStock> ProductStocks { get; set; }
        public DbSet<Inventory> Inventories { get; set; }

        public DbSet<InventoryAdjustment> InventoryAdjustments { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure LooseSack foreign keys to avoid cascade delete cycles
            modelBuilder.Entity<LooseSack>()
                .HasOne(ls => ls.Warehouse)
                .WithMany()
                .HasForeignKey(ls => ls.WarehouseId)
                .OnDelete(DeleteBehavior.Restrict); // Use Restrict instead of Cascade

            modelBuilder.Entity<LooseSack>()
                .HasOne(ls => ls.Product)
                .WithMany()
                .HasForeignKey(ls => ls.ProductId)
                .OnDelete(DeleteBehavior.Restrict); // Use Restrict instead of Cascade

            // Configure InventoryTransaction foreign keys to avoid cascade delete cycles
            modelBuilder.Entity<InventoryTransaction>()
                .HasOne(it => it.Warehouse)
                .WithMany()
                .HasForeignKey(it => it.WarehouseId)
                .OnDelete(DeleteBehavior.Restrict); // Use Restrict instead of Cascade

            // Configure Products foreign keys to avoid cascade delete cycles
            modelBuilder.Entity<Product>()
                .HasOne(p => p.Vendor)
                .WithMany(v => v.Products)
                .HasForeignKey(p => p.VendorId)
                .OnDelete(DeleteBehavior.Restrict); // Use Restrict instead of Cascade

            // Configure ProductUnit decimal precision
            modelBuilder.Entity<ProductUnit>()
                .Property(pu => pu.CustomConversionFactor)
                .HasColumnType("decimal(18,6)");

            // Configure decimal precision for all decimal properties
            foreach (var property in modelBuilder.Model
                .GetEntityTypes()
                .SelectMany(t => t.GetProperties())
                .Where(p => p.ClrType == typeof(decimal) && p.Name != "CustomConversionFactor"))
            {
                property.SetColumnType("decimal(18,2)");
            }
        }
    }
}

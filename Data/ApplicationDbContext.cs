using IMS.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace IMS.Data
{
    public class ApplicationDbContext : IdentityDbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        public DbSet<Customer> Customers { get; set; }
        public DbSet<Vendor> Vendors { get; set; }
        public DbSet<Warehouse> Warehouses { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<ProductVariant> ProductVariants { get; set; }
        public DbSet<ProductAttribute> ProductAttributes { get; set; }
        public DbSet<ProductAttributeValue> ProductAttributeValues { get; set; }
        public DbSet<VariantAttributeValue> VariantAttributeValues { get; set; }
        public DbSet<Batch> Batches { get; set; }
        public DbSet<PackConversion> PackConversions { get; set; }
        public DbSet<RepackOperation> RepackOperations { get; set; }
        public DbSet<InventoryTransaction> InventoryTransactions { get; set; }
        public DbSet<PurchaseTransaction> PurchaseTransactions { get; set; }
        public DbSet<SaleTransaction> SaleTransactions { get; set; }
        public DbSet<TransactionItem> TransactionItems { get; set; }
        public DbSet<JournalEntry> JournalEntries { get; set; }
        public DbSet<JournalEntryItem> JournalEntryItems { get; set; }
        public DbSet<Inventory> Inventories { get; set; }
        public DbSet<InventoryAdjustment> InventoryAdjustments { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Products belong to a vendor; restrict delete to avoid cascade cycles
            modelBuilder.Entity<Product>()
                .HasOne(p => p.Vendor)
                .WithMany(v => v.Products)
                .HasForeignKey(p => p.VendorId)
                .OnDelete(DeleteBehavior.Restrict);

            // Variant -> Product cascade is the only cascade path into variants
            modelBuilder.Entity<ProductVariant>()
                .HasOne(v => v.Product)
                .WithMany(p => p.Variants)
                .HasForeignKey(v => v.ProductId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ProductVariant>()
                .HasIndex(v => v.Sku)
                .IsUnique();

            // Inventory: one row per variant + warehouse + batch
            modelBuilder.Entity<Inventory>()
                .HasIndex(i => new { i.ProductVariantId, i.WarehouseId, i.BatchId })
                .IsUnique();

            modelBuilder.Entity<Inventory>()
                .HasOne(i => i.ProductVariant)
                .WithMany(v => v.Inventories)
                .HasForeignKey(i => i.ProductVariantId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Inventory>()
                .HasOne(i => i.Warehouse)
                .WithMany(w => w.Inventories)
                .HasForeignKey(i => i.WarehouseId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Inventory>()
                .HasOne(i => i.Batch)
                .WithMany(b => b.Inventories)
                .HasForeignKey(i => i.BatchId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Batch>()
                .HasOne(b => b.ProductVariant)
                .WithMany(v => v.Batches)
                .HasForeignKey(b => b.ProductVariantId)
                .OnDelete(DeleteBehavior.Restrict);

            // Pack conversion references two variants of the same product
            modelBuilder.Entity<PackConversion>()
                .HasOne(pc => pc.Product)
                .WithMany(p => p.PackConversions)
                .HasForeignKey(pc => pc.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<PackConversion>()
                .HasOne(pc => pc.FromVariant)
                .WithMany()
                .HasForeignKey(pc => pc.FromVariantId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<PackConversion>()
                .HasOne(pc => pc.ToVariant)
                .WithMany()
                .HasForeignKey(pc => pc.ToVariantId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<RepackOperation>()
                .HasOne(r => r.PackConversion)
                .WithMany()
                .HasForeignKey(r => r.PackConversionId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<RepackOperation>()
                .HasOne(r => r.Warehouse)
                .WithMany()
                .HasForeignKey(r => r.WarehouseId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<RepackOperation>()
                .HasOne(r => r.FromBatch)
                .WithMany()
                .HasForeignKey(r => r.FromBatchId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<RepackOperation>()
                .HasOne(r => r.ToBatch)
                .WithMany()
                .HasForeignKey(r => r.ToBatchId)
                .OnDelete(DeleteBehavior.Restrict);

            // Variant attribute values join table
            modelBuilder.Entity<VariantAttributeValue>()
                .HasOne(vav => vav.ProductVariant)
                .WithMany(v => v.AttributeValues)
                .HasForeignKey(vav => vav.ProductVariantId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<VariantAttributeValue>()
                .HasOne(vav => vav.AttributeValue)
                .WithMany(av => av.VariantAttributeValues)
                .HasForeignKey(vav => vav.ProductAttributeValueId)
                .OnDelete(DeleteBehavior.Restrict);

            // Transaction items reference variant/batch/warehouse without cascades
            modelBuilder.Entity<TransactionItem>()
                .HasOne(ti => ti.ProductVariant)
                .WithMany()
                .HasForeignKey(ti => ti.ProductVariantId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<TransactionItem>()
                .HasOne(ti => ti.Batch)
                .WithMany()
                .HasForeignKey(ti => ti.BatchId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<TransactionItem>()
                .HasOne(ti => ti.Warehouse)
                .WithMany()
                .HasForeignKey(ti => ti.WarehouseId)
                .OnDelete(DeleteBehavior.Restrict);

            // Inventory movement log
            modelBuilder.Entity<InventoryTransaction>()
                .HasOne(it => it.ProductVariant)
                .WithMany()
                .HasForeignKey(it => it.ProductVariantId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<InventoryTransaction>()
                .HasOne(it => it.Batch)
                .WithMany()
                .HasForeignKey(it => it.BatchId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<InventoryTransaction>()
                .HasOne(it => it.Warehouse)
                .WithMany()
                .HasForeignKey(it => it.WarehouseId)
                .OnDelete(DeleteBehavior.Restrict);

            // Adjustments
            modelBuilder.Entity<InventoryAdjustment>()
                .HasOne(a => a.ProductVariant)
                .WithMany()
                .HasForeignKey(a => a.ProductVariantId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<InventoryAdjustment>()
                .HasOne(a => a.Batch)
                .WithMany()
                .HasForeignKey(a => a.BatchId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<InventoryAdjustment>()
                .HasOne(a => a.Warehouse)
                .WithMany()
                .HasForeignKey(a => a.WarehouseId)
                .OnDelete(DeleteBehavior.Restrict);

            // Configure decimal precision for all decimal properties
            foreach (var property in modelBuilder.Model
                .GetEntityTypes()
                .SelectMany(t => t.GetProperties())
                .Where(p => p.ClrType == typeof(decimal)))
            {
                property.SetColumnType("decimal(18,2)");
            }
        }
    }
}

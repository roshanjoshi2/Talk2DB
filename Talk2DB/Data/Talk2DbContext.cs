using Microsoft.EntityFrameworkCore;
using Talk2DB.Models;

namespace Talk2DB.Data
{
    public class Talk2DbContext : DbContext
    {
        public Talk2DbContext(DbContextOptions<Talk2DbContext> options) : base(options)
        {
        }

        public DbSet<Product> Products => Set<Product>();
        public DbSet<Inventory> Inventories => Set<Inventory>();
        public DbSet<InventoryTransaction> InventoryTransactions => Set<InventoryTransaction>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Inventory>(entity =>
            {
                entity.ToTable("Inventory");
                entity.HasKey(i => i.InventoryId);

                entity.Property(i => i.Name).HasMaxLength(200);
                entity.Property(i => i.Description).HasMaxLength(1000);
                entity.Property(i => i.Department).HasMaxLength(100);
                entity.Property(i => i.Promotion).HasMaxLength(100);
                entity.Property(i => i.PromotionDescription).HasMaxLength(500);

                entity.Property(i => i.Size).HasPrecision(18, 3);
                entity.Property(i => i.Sell1For).HasPrecision(18, 2);

                // Stock is looked up by name from the chat layer far more often than by id.
                entity.HasIndex(i => i.Name);

                entity.HasData(ProductSeedData.Inventories);
            });

            modelBuilder.Entity<Product>(entity =>
            {
                entity.ToTable("Products");
                entity.HasKey(p => p.ProductId);

                entity.Property(p => p.Name).HasMaxLength(200);
                entity.Property(p => p.Description).HasMaxLength(1000);
                entity.Property(p => p.Department).HasMaxLength(100);
                entity.Property(p => p.Store).HasMaxLength(100);
                entity.Property(p => p.Promotion).HasMaxLength(100);
                entity.Property(p => p.PromotionDescription).HasMaxLength(500);

                entity.Property(p => p.Size).HasPrecision(18, 3);
                entity.Property(p => p.Sell1For).HasPrecision(18, 2);

                // The list screen filters on the store on nearly every request.
                entity.HasIndex(p => p.StoreId);

                // One store placement per item per store, so a send always has a single row
                // to top up rather than silently creating duplicates.
                entity.HasIndex(p => new { p.InventoryId, p.StoreId }).IsUnique();

                entity.HasOne(p => p.InventoryItem)
                      .WithMany(i => i.Products)
                      .HasForeignKey(p => p.InventoryId)
                      // Deleting a master row that still stocks stores would strand those rows.
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasData(ProductSeedData.Products);
            });

            modelBuilder.Entity<InventoryTransaction>(entity =>
            {
                entity.ToTable("InventoryTransactions");
                entity.HasKey(t => t.TransactionId);

                entity.Property(t => t.Store).HasMaxLength(100);
                entity.Property(t => t.Note).HasMaxLength(500);
                entity.Property(t => t.OccurredUtc).HasDefaultValueSql("GETUTCDATE()");

                entity.HasIndex(t => t.OccurredUtc);
                entity.HasIndex(t => t.InventoryId);

                entity.HasOne(t => t.Inventory)
                      .WithMany(i => i.Transactions)
                      .HasForeignKey(t => t.InventoryId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(t => t.Product)
                      .WithMany()
                      .HasForeignKey(t => t.ProductId)
                      // The movement stays in the log even when the store row is later removed.
                      .OnDelete(DeleteBehavior.SetNull);
            });

            base.OnModelCreating(modelBuilder);
        }
    }
}

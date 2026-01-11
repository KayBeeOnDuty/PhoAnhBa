using DemoLab1.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DemoLab1.Data
{
    public class AppDbContext : IdentityDbContext<ApplicationUser>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<User> AppUsers { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }
        public DbSet<CartItem> CartItems { get; set; }

        public DbSet<ProductOption> ProductOptions { get; set; }
        public DbSet<ProductOptionValue> ProductOptionValues { get; set; }

        public DbSet<ProductVariant> ProductVariants { get; set; }
        public DbSet<ProductVariantOption> ProductVariantOptions { get; set; }

        public DbSet<Combo> Combos { get; set; }
        public DbSet<ComboItem> ComboItems { get; set; }


        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // ============================================================
            // PRODUCT → PRODUCTVARIANT (1 - N)
            // Cascade OK
            // ============================================================
            modelBuilder.Entity<Product>()
                .HasMany(p => p.ProductVariants)
                .WithOne(v => v.Product)
                .HasForeignKey(v => v.ProductId)
                .OnDelete(DeleteBehavior.Cascade);

            // ============================================================
            // PRODUCTOPTION → PRODUCTOPTIONVALUE (1 - N)
            // Cascade an toàn
            // ============================================================
            modelBuilder.Entity<ProductOption>()
                .HasMany(o => o.ProductOptionValues)
                .WithOne(v => v.ProductOption)
                .HasForeignKey(v => v.ProductOptionId)
                .OnDelete(DeleteBehavior.Cascade);

            // ============================================================
            // PRODUCTVARIANT → PRODUCTVARIANTOPTION (1 - N)
            // Restrict để tránh multiple cascade paths
            // ============================================================
            modelBuilder.Entity<ProductVariant>()
                .HasMany(v => v.ProductVariantOptions)
                .WithOne(o => o.ProductVariant)
                .HasForeignKey(o => o.ProductVariantId)
                .OnDelete(DeleteBehavior.Restrict);

            // ============================================================
            // PRODUCTOPTIONVALUE → PRODUCTVARIANTOPTION (1 - N)
            // Restrict để tránh multiple cascade paths
            // ============================================================
            modelBuilder.Entity<ProductVariantOption>()
                .HasOne(vo => vo.ProductOptionValue)
                .WithMany(v => v.ProductVariantOptions)
                .HasForeignKey(vo => vo.ProductOptionValueId)
                .OnDelete(DeleteBehavior.Restrict);

            // ============================================================
            // COMBO → COMBOITEMS (1 - N)
            // Cascade hợp lý (xóa combo thì xóa items)
            // ============================================================
            modelBuilder.Entity<Combo>()
                .HasMany(c => c.ComboItems)
                .WithOne(ci => ci.Combo)
                .HasForeignKey(ci => ci.ComboId)
                .OnDelete(DeleteBehavior.Cascade);

            // ============================================================
            // PRODUCT → COMBOITEMS (1 - N)
            // Restrict để tránh conflict với Product → ProductVariants
            // ============================================================
            modelBuilder.Entity<Product>()
                .HasMany(p => p.ComboItems)
                .WithOne(ci => ci.Product)
                .HasForeignKey(ci => ci.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            // ============================================================
            // PRODUCTVARIANT → COMBOITEMS (1 - N) (OPTIONAL)
            // VERY IMPORTANT: ProductVariantId is optional => IsRequired(false)
            // Restrict delete
            // ============================================================
            modelBuilder.Entity<ProductVariant>()
                .HasMany(v => v.ComboItems)
                .WithOne(ci => ci.ProductVariant)
                .HasForeignKey(ci => ci.ProductVariantId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}


using ECommerce.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Api.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Cart> Carts => Set<Cart>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Inventory> Inventories => Set<Inventory>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // USERS
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(u => u.UserId);

            entity.Property(u => u.FullName)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(u => u.Email)
                .HasMaxLength(256)
                .IsRequired();

            entity.Property(u => u.NormalizedEmail)
                .HasMaxLength(256)
                .IsRequired();

            entity.HasIndex(u => u.NormalizedEmail)
                .IsUnique();

            entity.Property(u => u.PasswordHash)
                .IsRequired();

            entity.Property(u => u.Role)
                .HasConversion<string>()
                .HasMaxLength(30)
                .IsRequired()
                .HasDefaultValue(UserRole.Customer);

            entity.Property(u => u.CreatedAt)
                .IsRequired();
        });

        // CATEGORIES
        modelBuilder.Entity<Category>(entity =>
        {
            entity.HasKey(c => c.CategoryId);

            entity.Property(c => c.CategoryName)
                .HasMaxLength(100)
                .IsRequired();

            entity.HasIndex(c => c.CategoryName)
                .IsUnique();

            entity.Property(c => c.Description)
                .HasMaxLength(500);
        });

        // PRODUCTS
        modelBuilder.Entity<Product>(entity =>
        {
            entity.HasKey(p => p.ProductId);

            entity.Property(p => p.ProductName)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(p => p.Description)
                .HasMaxLength(1000);

            entity.Property(p => p.Price)
                .HasPrecision(18, 2);

            entity.Property(p => p.ImageUrl)
                .HasMaxLength(500);

            entity.HasOne(p => p.Category)
                .WithMany(c => c.Products)
                .HasForeignKey(p => p.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(p => p.ProductName);

            entity.HasIndex(p => p.Price);

            entity.HasIndex(p => p.IsActive);

            entity.ToTable(t =>
                t.HasCheckConstraint(
                    "CK_Products_Price",
                    "[Price] >= 0"));
        });

        // CART
        modelBuilder.Entity<Cart>(entity =>
        {
            entity.HasKey(c => c.CartId);

            entity.HasIndex(c => c.UserId)
                .IsUnique();

            entity.HasOne(c => c.User)
                .WithOne(u => u.Cart)
                .HasForeignKey<Cart>(c => c.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // CART ITEMS
        modelBuilder.Entity<CartItem>(entity =>
        {
            entity.HasKey(ci => ci.CartItemId);

            entity.HasIndex(ci => new { ci.CartId, ci.ProductId })
                .IsUnique();

            entity.HasOne(ci => ci.Cart)
                .WithMany(c => c.CartItems)
                .HasForeignKey(ci => ci.CartId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(ci => ci.Product)
                .WithMany(p => p.CartItems)
                .HasForeignKey(ci => ci.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.ToTable(t =>
                t.HasCheckConstraint(
                    "CK_CartItems_Quantity",
                    "[Quantity] > 0"));
        });

        // ORDERS
        modelBuilder.Entity<Order>(entity =>
        {
            entity.HasKey(o => o.OrderId);

            entity.Property(o => o.TotalAmount)
                .HasPrecision(18, 2);

            entity.Property(o => o.Status)
                .HasConversion<string>()
                .HasMaxLength(20);

            entity.Property(o => o.ShippingFullName)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(o => o.ShippingAddress)
                .HasMaxLength(250)
                .IsRequired();

            entity.Property(o => o.ShippingCity)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(o => o.ShippingPostalCode)
                .HasMaxLength(15)
                .IsRequired();

            entity.Property(o => o.ShippingPhone)
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(o => o.Notes)
                .HasMaxLength(500);

            entity.HasIndex(o => o.OrderDate);

            entity.HasIndex(o => o.Status);

            entity.HasOne(o => o.User)
                .WithMany(u => u.Orders)
                .HasForeignKey(o => o.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.ToTable(t =>
                t.HasCheckConstraint(
                    "CK_Orders_TotalAmount",
                    "[TotalAmount] >= 0"));
        });

        // ORDER ITEMS
        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.HasKey(oi => oi.OrderItemId);

            entity.Property(oi => oi.UnitPrice)
                .HasPrecision(18, 2);

            entity.HasOne(oi => oi.Order)
                .WithMany(o => o.OrderItems)
                .HasForeignKey(oi => oi.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(oi => oi.Product)
                .WithMany(p => p.OrderItems)
                .HasForeignKey(oi => oi.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.ToTable(t =>
            {
                t.HasCheckConstraint(
                    "CK_OrderItems_Quantity",
                    "[Quantity] > 0");

                t.HasCheckConstraint(
                    "CK_OrderItems_UnitPrice",
                    "[UnitPrice] >= 0");
            });
        });

        // PAYMENTS
        modelBuilder.Entity<Payment>(entity =>
        {
            entity.HasKey(p => p.PaymentId);

            entity.HasIndex(p => p.OrderId)
                .IsUnique();

            entity.Property(p => p.Amount)
                .HasPrecision(18, 2);

            entity.Property(p => p.PaymentMethod)
                .HasConversion<string>()
                .HasMaxLength(30);

            entity.Property(p => p.PaymentStatus)
                .HasConversion<string>()
                .HasMaxLength(20);

            entity.Property(p => p.TransactionReference)
                .HasMaxLength(100);

            entity.HasOne(p => p.Order)
                .WithOne(o => o.Payment)
                .HasForeignKey<Payment>(p => p.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.ToTable(t =>
                t.HasCheckConstraint(
                    "CK_Payments_Amount",
                    "[Amount] >= 0"));
        });

        // INVENTORY
        modelBuilder.Entity<Inventory>(entity =>
        {
            entity.HasKey(i => i.InventoryId);

            entity.HasIndex(i => i.ProductId)
                .IsUnique();

            entity.HasOne(i => i.Product)
                .WithOne(p => p.Inventory)
                .HasForeignKey<Inventory>(i => i.ProductId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.ToTable(t =>
            {
                t.HasCheckConstraint(
                    "CK_Inventory_Stock",
                    "[StockQuantity] >= 0");

                t.HasCheckConstraint(
                    "CK_Inventory_Reorder",
                    "[ReorderLevel] >= 0");
            });
        });
    }
}

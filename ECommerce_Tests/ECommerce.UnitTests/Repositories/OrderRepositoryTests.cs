using ECommerce.Api.Data;
using ECommerce.Api.Models;
using ECommerce.Api.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.UnitTests.Repositories;

public class OrderRepositoryTests
{
    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var context = new ApplicationDbContext(options);

        context.Users.Add(new User
        {
            UserId = 1,
            FullName = "Customer One",
            Email = "customer@example.com",
            NormalizedEmail = "CUSTOMER@EXAMPLE.COM",
            PasswordHash = "hash",
            Role = UserRole.Customer
        });

        context.Categories.Add(new Category
        {
            CategoryId = 1,
            CategoryName = "Electronics",
            IsActive = true
        });

        context.Products.Add(new Product
        {
            ProductId = 1,
            ProductName = "Laptop",
            Price = 50000m,
            CategoryId = 1,
            IsActive = true,
            Inventory = new Inventory { InventoryId = 1, ProductId = 1, StockQuantity = 5, ReorderLevel = 1 }
        });

        context.SaveChanges();
        return context;
    }

    [Fact]
    public async Task CreateAndQueryOrders_ReturnsOrderWithItemsAndPayment()
    {
        using var context = CreateContext();
        var repository = new OrderRepository(context);

        var order = new Order
        {
            UserId = 1,
            OrderDate = DateTime.UtcNow,
            TotalAmount = 50000m,
            Status = OrderStatus.Confirmed,
            ShippingFullName = "Customer One",
            ShippingAddress = "100 Main St",
            ShippingCity = "Bengaluru",
            ShippingPostalCode = "560001",
            ShippingPhone = "9876543210",
            OrderItems = new List<OrderItem>
            {
                new() { ProductId = 1, Quantity = 1, UnitPrice = 50000m }
            }
        };

        await repository.CreateOrderAsync(order);
        await repository.AddPaymentAsync(new Payment
        {
            OrderId = order.OrderId,
            Amount = 50000m,
            PaymentMethod = PaymentMethod.Upi,
            PaymentStatus = PaymentStatus.Successful,
            TransactionReference = "UPI-TEST-123",
            PaymentDate = DateTime.UtcNow
        });

        var loaded = await repository.GetByIdAsync(order.OrderId);
        var userOrders = await repository.GetByUserIdAsync(1);

        Assert.NotNull(loaded);
        Assert.Single(loaded.OrderItems);
        Assert.NotNull(loaded.Payment);
        Assert.Equal("UPI-TEST-123", loaded.Payment.TransactionReference);
        Assert.Single(userOrders);
    }
}

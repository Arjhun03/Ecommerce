using ECommerce.Api.Data;
using ECommerce.Api.Models;
using ECommerce.Api.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.UnitTests.Repositories;

public class DashboardRepositoryTests
{
    private static ApplicationDbContext CreateSeededContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var context = new ApplicationDbContext(options);

        context.Users.AddRange(
            new User { UserId = 1, FullName = "Admin", Email = "a@test.com", NormalizedEmail = "A@TEST.COM", PasswordHash = "h", Role = UserRole.Admin },
            new User { UserId = 2, FullName = "Customer 1", Email = "c1@test.com", NormalizedEmail = "C1@TEST.COM", PasswordHash = "h", Role = UserRole.Customer }
        );

        context.Categories.AddRange(
            new Category { CategoryId = 1, CategoryName = "Electronics", IsActive = true },
            new Category { CategoryId = 2, CategoryName = "Accessories", IsActive = true }
        );

        context.Products.AddRange(
            new Product
            {
                ProductId = 1,
                ProductName = "Laptop",
                Price = 50000m,
                CategoryId = 1,
                IsActive = true,
                Inventory = new Inventory { InventoryId = 1, ProductId = 1, StockQuantity = 2, ReorderLevel = 3 }
            },
            new Product
            {
                ProductId = 2,
                ProductName = "Mouse",
                Price = 1000m,
                CategoryId = 2,
                IsActive = true,
                Inventory = new Inventory { InventoryId = 2, ProductId = 2, StockQuantity = 10, ReorderLevel = 2 }
            }
        );

        context.Orders.AddRange(
            new Order
            {
                OrderId = 1,
                UserId = 2,
                TotalAmount = 52000m,
                Status = OrderStatus.Confirmed,
                OrderDate = DateTime.UtcNow.AddDays(-1),
                ShippingFullName = "Customer 1",
                ShippingAddress = "Addr",
                ShippingCity = "City",
                ShippingPostalCode = "560001",
                ShippingPhone = "9876543210",
                OrderItems = new List<OrderItem>
                {
                    new() { OrderItemId = 1, ProductId = 1, Quantity = 1, UnitPrice = 50000m },
                    new() { OrderItemId = 2, ProductId = 2, Quantity = 2, UnitPrice = 1000m }
                }
            },
            new Order
            {
                OrderId = 2,
                UserId = 2,
                TotalAmount = 1000m,
                Status = OrderStatus.Cancelled,
                OrderDate = DateTime.UtcNow,
                ShippingFullName = "Customer 1",
                ShippingAddress = "Addr",
                ShippingCity = "City",
                ShippingPostalCode = "560001",
                ShippingPhone = "9876543210",
                OrderItems = new List<OrderItem>
                {
                    new() { OrderItemId = 3, ProductId = 2, Quantity = 1, UnitPrice = 1000m }
                }
            }
        );

        context.SaveChanges();
        return context;
    }

    [Fact]
    public async Task DashboardAggregateQueries_ReturnCorrectGroupedResults()
    {
        using var context = CreateSeededContext();
        var repo = new DashboardRepository(context);

        var customerCount = await repo.GetTotalCustomersCountAsync();
        var statusBreakdown = await repo.GetOrderStatusBreakdownAsync();
        var categorySales = await repo.GetCategorySalesAsync();
        var topProducts = await repo.GetTopSellingProductsAsync(5);
        var lowStock = await repo.GetLowStockInventoriesAsync();

        Assert.Equal(1, customerCount);
        Assert.Equal(2, statusBreakdown.Count);
        Assert.Equal(2, categorySales.Count);
        Assert.Equal("Electronics", categorySales[0].CategoryName);
        Assert.Equal(50000m, categorySales[0].TotalRevenue);
        // Cancelled Mouse order is excluded so Mouse has 2 units sold (not 3)
        Assert.Equal("Mouse", topProducts[0].ProductName);
        Assert.Equal(2, topProducts[0].UnitsSold);
        Assert.Single(lowStock);
        Assert.Equal(1, lowStock[0].ProductId);
    }
}

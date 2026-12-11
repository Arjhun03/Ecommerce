using ECommerce.Api.DTOs.Dashboard;
using ECommerce.Api.Models;
using ECommerce.Api.Repositories.Interfaces;
using ECommerce.Api.Services;
using Moq;

namespace ECommerce.UnitTests.Services;

public class DashboardServiceTests
{
    private readonly Mock<IDashboardRepository> _dashboardRepositoryMock;
    private readonly DashboardService _dashboardService;

    public DashboardServiceTests()
    {
        _dashboardRepositoryMock = new Mock<IDashboardRepository>();
        _dashboardService = new DashboardService(_dashboardRepositoryMock.Object);
    }

    [Fact]
    public async Task GetSummaryAsync_CalculatesTotalsAndExcludesCancelledFromRevenue()
    {
        _dashboardRepositoryMock.Setup(r => r.GetTotalProductsCountAsync()).ReturnsAsync(10);
        _dashboardRepositoryMock.Setup(r => r.GetActiveProductsCountAsync()).ReturnsAsync(8);
        _dashboardRepositoryMock.Setup(r => r.GetTotalCategoriesCountAsync()).ReturnsAsync(3);
        _dashboardRepositoryMock.Setup(r => r.GetTotalCustomersCountAsync()).ReturnsAsync(25);
        _dashboardRepositoryMock.Setup(r => r.GetOrderStatusBreakdownAsync()).ReturnsAsync(new List<OrderStatusBreakdownDto>
        {
            new() { Status = "Confirmed", OrderCount = 3, TotalAmount = 15000m },
            new() { Status = "Delivered", OrderCount = 2, TotalAmount = 10000m },
            new() { Status = "Cancelled", OrderCount = 1, TotalAmount = 5000m }
        });
        _dashboardRepositoryMock.Setup(r => r.GetCategorySalesAsync()).ReturnsAsync(new List<CategorySalesDto>
        {
            new() { CategoryId = 1, CategoryName = "Electronics", UnitsSold = 5, TotalRevenue = 25000m }
        });
        _dashboardRepositoryMock.Setup(r => r.GetTopSellingProductsAsync(5)).ReturnsAsync(new List<TopProductDto>
        {
            new() { ProductId = 1, ProductName = "Laptop", UnitsSold = 3, TotalRevenue = 20000m }
        });
        _dashboardRepositoryMock.Setup(r => r.GetLowStockInventoriesAsync()).ReturnsAsync(new List<Inventory>
        {
            new()
            {
                InventoryId = 1,
                ProductId = 1,
                StockQuantity = 0,
                ReorderLevel = 2,
                Product = new Product
                {
                    ProductId = 1,
                    ProductName = "OutProduct",
                    Category = new Category { CategoryId = 1, CategoryName = "Electronics" }
                }
            },
            new()
            {
                InventoryId = 2,
                ProductId = 2,
                StockQuantity = 2,
                ReorderLevel = 3,
                Product = new Product
                {
                    ProductId = 2,
                    ProductName = "LowProduct",
                    Category = new Category { CategoryId = 1, CategoryName = "Electronics" }
                }
            }
        });
        _dashboardRepositoryMock.Setup(r => r.GetRecentOrdersAsync(5)).ReturnsAsync(new List<Order>
        {
            new()
            {
                OrderId = 50,
                TotalAmount = 5000m,
                Status = OrderStatus.Confirmed,
                OrderDate = DateTime.UtcNow,
                ShippingFullName = "Arjhun",
                User = new User { UserId = 2, FullName = "Arjhun Tester" }
            }
        });

        var summary = await _dashboardService.GetSummaryAsync();

        Assert.Equal(10, summary.TotalProducts);
        Assert.Equal(8, summary.ActiveProducts);
        Assert.Equal(3, summary.TotalCategories);
        Assert.Equal(25, summary.TotalCustomers);
        Assert.Equal(6, summary.TotalOrders);
        // Cancelled order (5000) excluded from revenue: 15000 + 10000 = 25000
        Assert.Equal(25000m, summary.TotalRevenue);
        Assert.Equal(1, summary.LowStockCount);
        Assert.Equal(1, summary.OutOfStockCount);
        Assert.Single(summary.CategorySales);
        Assert.Single(summary.TopSellingProducts);
        Assert.Single(summary.RecentOrders);
        Assert.Equal("Arjhun Tester", summary.RecentOrders[0].CustomerName);
    }

    [Theory]
    [InlineData(0, 5)]
    [InlineData(51, 5)]
    [InlineData(5, 0)]
    [InlineData(5, 51)]
    public async Task GetSummaryAsync_WithInvalidCounts_ThrowsArgumentException(
        int topProducts,
        int recentOrders)
    {
        await Assert.ThrowsAsync<ArgumentException>(
            () => _dashboardService.GetSummaryAsync(topProducts, recentOrders));
    }
}

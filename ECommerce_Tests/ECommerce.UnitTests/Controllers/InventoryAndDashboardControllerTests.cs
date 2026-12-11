using ECommerce.Api.Controllers;
using ECommerce.Api.DTOs.Dashboard;
using ECommerce.Api.DTOs.Inventory;
using ECommerce.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace ECommerce.UnitTests.Controllers;

public class InventoryAndDashboardControllerTests
{
    [Fact]
    public void Controllers_RequireAdminRoleAuthorization()
    {
        var invAuth = typeof(InventoryController)
            .GetCustomAttributes(typeof(AuthorizeAttribute), true)
            .OfType<AuthorizeAttribute>()
            .FirstOrDefault();

        var dashAuth = typeof(DashboardController)
            .GetCustomAttributes(typeof(AuthorizeAttribute), true)
            .OfType<AuthorizeAttribute>()
            .FirstOrDefault();

        Assert.Equal("Admin", invAuth?.Roles);
        Assert.Equal("Admin", dashAuth?.Roles);
    }

    [Fact]
    public async Task InventoryController_AdjustStock_ReturnsOkAndHandlesErrors()
    {
        var mockService = new Mock<IInventoryService>();
        var controller = new InventoryController(mockService.Object);
        var dto = new AdjustStockDto { QuantityChange = 5 };
        var expected = new InventoryResponseDto { ProductId = 1, StockQuantity = 15 };

        mockService.Setup(s => s.AdjustStockAsync(1, dto)).ReturnsAsync(expected);

        var ok = Assert.IsType<OkObjectResult>(await controller.AdjustStock(1, dto));
        Assert.Equal(expected, ok.Value);

        mockService
            .Setup(s => s.AdjustStockAsync(1, dto))
            .ThrowsAsync(new InvalidOperationException("Cannot reduce below zero."));

        Assert.IsType<BadRequestObjectResult>(await controller.AdjustStock(1, dto));
    }

    [Fact]
    public async Task DashboardController_GetSummary_ReturnsOk()
    {
        var mockService = new Mock<IDashboardService>();
        var controller = new DashboardController(mockService.Object);
        var expected = new DashboardSummaryDto { TotalOrders = 10, TotalRevenue = 50000m };

        mockService.Setup(s => s.GetSummaryAsync(5, 5)).ReturnsAsync(expected);

        var ok = Assert.IsType<OkObjectResult>(await controller.GetSummary());
        Assert.Equal(expected, ok.Value);
    }
}

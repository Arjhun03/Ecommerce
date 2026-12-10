using System.Security.Claims;
using ECommerce.Api.Controllers;
using ECommerce.Api.DTOs.Orders;
using ECommerce.Api.Models;
using ECommerce.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace ECommerce.UnitTests.Controllers;

public class OrdersControllerTests
{
    private readonly Mock<IOrderService> _orderServiceMock;
    private readonly OrdersController _controller;

    public OrdersControllerTests()
    {
        _orderServiceMock = new Mock<IOrderService>();
        _controller = new OrdersController(_orderServiceMock.Object);
    }

    private void SetUserClaims(int? userId, string role = "Customer")
    {
        var claims = new List<Claim> { new("role", role) };
        if (userId.HasValue)
        {
            claims.Add(new Claim("sub", userId.Value.ToString()));
        }

        var identity = new ClaimsIdentity(claims, "TestAuth");
        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(identity)
            }
        };
    }

    [Fact]
    public void OrdersController_RequiresAuthorizationAndRoleAttributes()
    {
        var controllerAuth = typeof(OrdersController)
            .GetCustomAttributes(typeof(AuthorizeAttribute), true)
            .OfType<AuthorizeAttribute>()
            .FirstOrDefault();

        var checkoutAuth = typeof(OrdersController)
            .GetMethod(nameof(OrdersController.Checkout))!
            .GetCustomAttributes(typeof(AuthorizeAttribute), true)
            .OfType<AuthorizeAttribute>()
            .FirstOrDefault();

        var adminListAuth = typeof(OrdersController)
            .GetMethod(nameof(OrdersController.GetAllOrders))!
            .GetCustomAttributes(typeof(AuthorizeAttribute), true)
            .OfType<AuthorizeAttribute>()
            .FirstOrDefault();

        Assert.NotNull(controllerAuth);
        Assert.Equal("Customer", checkoutAuth?.Roles);
        Assert.Equal("Admin", adminListAuth?.Roles);
    }

    [Fact]
    public async Task Checkout_WithoutUserClaim_ReturnsUnauthorized()
    {
        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity())
            }
        };

        var result = await _controller.Checkout(new CheckoutRequestDto());

        Assert.IsType<UnauthorizedObjectResult>(result);
    }

    [Fact]
    public async Task Checkout_WhenValid_ReturnsCreatedAtAction()
    {
        SetUserClaims(5);
        var dto = new CheckoutRequestDto
        {
            ShippingFullName = "Customer",
            ShippingAddress = "123 Street",
            ShippingCity = "Chennai",
            ShippingPostalCode = "600001",
            ShippingPhone = "9876543210",
            PaymentMethod = PaymentMethod.CashOnDelivery
        };
        var expected = new OrderResponseDto { OrderId = 42, UserId = 5, TotalAmount = 1500m };

        _orderServiceMock.Setup(s => s.CheckoutAsync(5, dto)).ReturnsAsync(expected);

        var result = await _controller.Checkout(dto);

        var created = Assert.IsType<CreatedAtActionResult>(result);
        Assert.Equal(42, created.RouteValues?["id"]);
        Assert.Equal(expected, created.Value);
    }

    [Fact]
    public async Task Checkout_WhenBusinessRuleFails_ReturnsBadRequest()
    {
        SetUserClaims(5);
        var dto = new CheckoutRequestDto();

        _orderServiceMock
            .Setup(s => s.CheckoutAsync(5, dto))
            .ThrowsAsync(new InvalidOperationException("Your shopping cart is empty."));

        var result = await _controller.Checkout(dto);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task GetMyOrders_ReturnsOkWithOrders()
    {
        SetUserClaims(5);
        var expected = new List<OrderResponseDto> { new() { OrderId = 1, UserId = 5 } };
        _orderServiceMock.Setup(s => s.GetMyOrdersAsync(5)).ReturnsAsync(expected);

        var result = await _controller.GetMyOrders();

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(expected, ok.Value);
    }

    [Fact]
    public async Task CancelOrder_WhenUnauthorized_ReturnsForbidden()
    {
        SetUserClaims(5);
        _orderServiceMock
            .Setup(s => s.CancelOrderAsync(5, 10, false))
            .ThrowsAsync(new UnauthorizedAccessException("Forbidden"));

        var result = await _controller.CancelOrder(10);

        var obj = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status403Forbidden, obj.StatusCode);
    }

    [Fact]
    public async Task UpdateOrderStatus_WhenOrderNotFound_ReturnsNotFound()
    {
        SetUserClaims(1, "Admin");
        var dto = new UpdateOrderStatusDto { Status = OrderStatus.Shipped };

        _orderServiceMock
            .Setup(s => s.UpdateOrderStatusAsync(99, dto))
            .ThrowsAsync(new KeyNotFoundException("Order not found."));

        var result = await _controller.UpdateOrderStatus(99, dto);

        Assert.IsType<NotFoundObjectResult>(result);
    }
}

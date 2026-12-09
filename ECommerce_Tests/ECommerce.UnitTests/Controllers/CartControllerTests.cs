using System.Security.Claims;
using ECommerce.Api.Controllers;
using ECommerce.Api.DTOs.Cart;
using ECommerce.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace ECommerce.UnitTests.Controllers;

public class CartControllerTests
{
    private readonly Mock<ICartService> _cartServiceMock;
    private readonly CartController _controller;

    public CartControllerTests()
    {
        _cartServiceMock = new Mock<ICartService>();
        _controller = new CartController(_cartServiceMock.Object);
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
    public void CartController_RequiresCustomerAuthorization()
    {
        var authorizeAttr = typeof(CartController)
            .GetCustomAttributes(typeof(AuthorizeAttribute), true)
            .OfType<AuthorizeAttribute>()
            .FirstOrDefault();

        Assert.NotNull(authorizeAttr);
        Assert.Equal("Customer", authorizeAttr.Roles);
    }

    [Fact]
    public async Task GetCart_WithoutAuthenticatedUserClaim_ReturnsUnauthorized()
    {
        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity())
            }
        };

        var result = await _controller.GetCart();

        Assert.IsType<UnauthorizedObjectResult>(result);
    }

    [Fact]
    public async Task GetCart_WithAuthenticatedCustomer_ReturnsOk()
    {
        SetUserClaims(5);
        var expected = new CartResponseDto { CartId = 1, UserId = 5, TotalAmount = 100m, TotalItems = 1 };
        _cartServiceMock.Setup(s => s.GetCartAsync(5)).ReturnsAsync(expected);

        var result = await _controller.GetCart();

        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(expected, okResult.Value);
    }

    [Fact]
    public async Task AddItem_WhenValid_ReturnsCreated()
    {
        SetUserClaims(5);
        var dto = new AddCartItemDto { ProductId = 1, Quantity = 2 };
        var expected = new CartResponseDto { CartId = 1, UserId = 5, TotalItems = 2, TotalAmount = 200m };

        _cartServiceMock.Setup(s => s.AddItemAsync(5, dto)).ReturnsAsync(expected);

        var result = await _controller.AddItem(dto);

        var objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status201Created, objectResult.StatusCode);
        Assert.Equal(expected, objectResult.Value);
    }

    [Fact]
    public async Task UpdateItem_WhenUnauthorizedAccessException_ReturnsForbidden()
    {
        SetUserClaims(5);
        var dto = new UpdateCartItemDto { Quantity = 2 };

        _cartServiceMock
            .Setup(s => s.UpdateItemQuantityAsync(5, 9, dto))
            .ThrowsAsync(new UnauthorizedAccessException("Forbidden"));

        var result = await _controller.UpdateItem(9, dto);

        var objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status403Forbidden, objectResult.StatusCode);
    }

    [Fact]
    public async Task RemoveItem_WhenNotFound_ReturnsNotFound()
    {
        SetUserClaims(5);
        _cartServiceMock
            .Setup(s => s.RemoveItemAsync(5, 99))
            .ThrowsAsync(new KeyNotFoundException("Cart item not found."));

        var result = await _controller.RemoveItem(99);

        Assert.IsType<NotFoundObjectResult>(result);
    }
}

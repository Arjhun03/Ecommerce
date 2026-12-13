using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using ECommerce.Api.Data;
using ECommerce.Api.DTOs.Auth;
using ECommerce.Api.DTOs.Cart;
using ECommerce.Api.DTOs.Categories;
using ECommerce.Api.DTOs.Inventory;
using ECommerce.Api.DTOs.Orders;
using ECommerce.Api.DTOs.Products;
using ECommerce.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;

namespace ECommerce.UnitTests.Integration;

public class DatabaseAndRegressionEdgeCaseTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public DatabaseAndRegressionEdgeCaseTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private async Task<string> RegisterAndLoginCustomerAsync(HttpClient client)
    {
        var email = $"edge-{Guid.NewGuid():N}@test.com";
        var registerRes = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequestDto
        {
            FullName = "Edge Tester",
            Email = email,
            Password = "Password123!"
        });
        registerRes.EnsureSuccessStatusCode();

        var loginRes = await client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Email = email,
            Password = "Password123!"
        });
        loginRes.EnsureSuccessStatusCode();
        var login = await loginRes.Content.ReadFromJsonAsync<LoginResponseDto>();
        return login!.AccessToken;
    }

    private async Task<string> LoginAdminAsync(HttpClient client)
    {
        var loginRes = await client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Email = "admin@integration.test",
            Password = "AdminPass123!"
        });
        loginRes.EnsureSuccessStatusCode();
        var login = await loginRes.Content.ReadFromJsonAsync<LoginResponseDto>();
        return login!.AccessToken;
    }

    [Fact]
    public void DbContextModel_ContainsExpectedConstraintsAndIndexes()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var model = db.GetService<IDesignTimeModel>().Model;

        var productEntity = model.FindEntityType(typeof(Product))!;
        Assert.Contains(productEntity.GetCheckConstraints(), c => c.Name == "CK_Products_Price");
        Assert.Contains(productEntity.GetIndexes(), i => i.Properties.Any(p => p.Name == nameof(Product.ProductName)));
        Assert.Contains(productEntity.GetIndexes(), i => i.Properties.Any(p => p.Name == nameof(Product.Price)));
        Assert.Contains(productEntity.GetIndexes(), i => i.Properties.Any(p => p.Name == nameof(Product.IsActive)));

        var cartItemEntity = model.FindEntityType(typeof(CartItem))!;
        Assert.Contains(cartItemEntity.GetCheckConstraints(), c => c.Name == "CK_CartItems_Quantity");
        Assert.Contains(cartItemEntity.GetIndexes(), i =>
            i.IsUnique &&
            i.Properties.Select(p => p.Name).SequenceEqual(new[] { nameof(CartItem.CartId), nameof(CartItem.ProductId) }));

        var orderEntity = model.FindEntityType(typeof(Order))!;
        Assert.Contains(orderEntity.GetCheckConstraints(), c => c.Name == "CK_Orders_TotalAmount");
        Assert.Contains(orderEntity.GetIndexes(), i => i.Properties.Any(p => p.Name == nameof(Order.OrderDate)));
        Assert.Contains(orderEntity.GetIndexes(), i => i.Properties.Any(p => p.Name == nameof(Order.Status)));

        var paymentEntity = model.FindEntityType(typeof(Payment))!;
        Assert.Contains(paymentEntity.GetCheckConstraints(), c => c.Name == "CK_Payments_Amount");
        Assert.Contains(paymentEntity.GetIndexes(), i => i.IsUnique && i.Properties.Any(p => p.Name == nameof(Payment.OrderId)));

        var inventoryEntity = model.FindEntityType(typeof(Inventory))!;
        Assert.Contains(inventoryEntity.GetCheckConstraints(), c => c.Name == "CK_Inventory_Stock");
        Assert.Contains(inventoryEntity.GetCheckConstraints(), c => c.Name == "CK_Inventory_Reorder");
        Assert.Contains(inventoryEntity.GetIndexes(), i => i.IsUnique && i.Properties.Any(p => p.Name == nameof(Inventory.ProductId)));
    }

    [Theory]
    [InlineData("/api/products?minPrice=500&maxPrice=100")]
    [InlineData("/api/products?pageNumber=0&pageSize=10")]
    [InlineData("/api/products?sortBy=rating")]
    public async Task ProductCatalog_WithInvalidQueryParameters_ReturnsBadRequest(string url)
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync(url);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task EdgeCases_OutOfStockEmptyCartCrossUserOrderAndInvalidTransitions_ReturnExpectedErrors()
    {
        using var adminClient = _factory.CreateClient();
        var adminToken = await LoginAdminAsync(adminClient);
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

        var catRes = await adminClient.PostAsJsonAsync("/api/categories", new CreateCategoryDto
        {
            CategoryName = $"EdgeCat-{Guid.NewGuid():N}"[..18],
            IsActive = true
        });
        var category = await catRes.Content.ReadFromJsonAsync<CategoryResponseDto>();

        var zeroStockRes = await adminClient.PostAsJsonAsync("/api/products", new CreateProductDto
        {
            ProductName = "Out Of Stock Item",
            Price = 500m,
            CategoryId = category!.CategoryId,
            IsActive = true,
            StockQuantity = 0
        });
        var zeroStockProduct = await zeroStockRes.Content.ReadFromJsonAsync<ProductResponseDto>();

        var limitedRes = await adminClient.PostAsJsonAsync("/api/products", new CreateProductDto
        {
            ProductName = "Limited Item",
            Price = 1200m,
            CategoryId = category.CategoryId,
            IsActive = true,
            StockQuantity = 2
        });
        var limitedProduct = await limitedRes.Content.ReadFromJsonAsync<ProductResponseDto>();

        // Admin cannot reduce stock below zero
        var negativeAdjustRes = await adminClient.PatchAsJsonAsync(
            $"/api/inventory/product/{limitedProduct!.ProductId}/adjust",
            new AdjustStockDto { QuantityChange = -10 });
        Assert.Equal(HttpStatusCode.BadRequest, negativeAdjustRes.StatusCode);

        // Customer 1 cannot add out-of-stock item
        using var customer1Client = _factory.CreateClient();
        var token1 = await RegisterAndLoginCustomerAsync(customer1Client);
        customer1Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token1);

        var addOutRes = await customer1Client.PostAsJsonAsync("/api/cart/items", new AddCartItemDto
        {
            ProductId = zeroStockProduct!.ProductId,
            Quantity = 1
        });
        Assert.Equal(HttpStatusCode.BadRequest, addOutRes.StatusCode);

        // Customer 1 cannot checkout with empty cart
        var emptyCheckoutRes = await customer1Client.PostAsJsonAsync("/api/orders/checkout", new CheckoutRequestDto
        {
            ShippingFullName = "Edge Tester",
            ShippingAddress = "42 Main Road",
            ShippingCity = "Chennai",
            ShippingPostalCode = "600001",
            ShippingPhone = "9876543210",
            PaymentMethod = PaymentMethod.CashOnDelivery
        });
        Assert.Equal(HttpStatusCode.BadRequest, emptyCheckoutRes.StatusCode);

        // Customer 1 adds valid item, checks out
        await customer1Client.PostAsJsonAsync("/api/cart/items", new AddCartItemDto
        {
            ProductId = limitedProduct.ProductId,
            Quantity = 1
        });
        var orderRes = await customer1Client.PostAsJsonAsync("/api/orders/checkout", new CheckoutRequestDto
        {
            ShippingFullName = "Edge Tester",
            ShippingAddress = "42 Main Road",
            ShippingCity = "Chennai",
            ShippingPostalCode = "600001",
            ShippingPhone = "9876543210",
            PaymentMethod = PaymentMethod.CashOnDelivery
        });
        Assert.Equal(HttpStatusCode.Created, orderRes.StatusCode);
        var order = await orderRes.Content.ReadFromJsonAsync<OrderResponseDto>();

        // Customer 2 cannot view or cancel Customer 1's order
        using var customer2Client = _factory.CreateClient();
        var token2 = await RegisterAndLoginCustomerAsync(customer2Client);
        customer2Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token2);

        Assert.Equal(HttpStatusCode.Forbidden, (await customer2Client.GetAsync($"/api/orders/{order!.OrderId}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await customer2Client.PostAsync($"/api/orders/{order.OrderId}/cancel", null)).StatusCode);

        // Admin cannot skip Shipped (Confirmed -> Delivered directly)
        var badTransitionRes = await adminClient.PutAsJsonAsync(
            $"/api/orders/{order.OrderId}/status",
            new UpdateOrderStatusDto { Status = OrderStatus.Delivered });
        Assert.Equal(HttpStatusCode.BadRequest, badTransitionRes.StatusCode);
    }
}

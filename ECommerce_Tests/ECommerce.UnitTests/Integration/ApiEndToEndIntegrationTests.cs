using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using ECommerce.Api.DTOs.Auth;
using ECommerce.Api.DTOs.Cart;
using ECommerce.Api.DTOs.Categories;
using ECommerce.Api.DTOs.Common;
using ECommerce.Api.DTOs.Dashboard;
using ECommerce.Api.DTOs.Inventory;
using ECommerce.Api.DTOs.Orders;
using ECommerce.Api.DTOs.Products;
using ECommerce.Api.Models;

namespace ECommerce.UnitTests.Integration;

public class ApiEndToEndIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public ApiEndToEndIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private async Task<string> LoginAsync(HttpClient client, string email, string password)
    {
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Email = email,
            Password = password
        });

        response.EnsureSuccessStatusCode();
        var login = await response.Content.ReadFromJsonAsync<LoginResponseDto>();
        Assert.NotNull(login);
        return login.AccessToken;
    }

    [Fact]
    public async Task HealthEndpoint_ReturnsOkAndSecurityHeaders()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
    }

    [Fact]
    public async Task ProtectedEndpoints_EnforceAuthenticationAndRoleAuthorization()
    {
        using var client = _factory.CreateClient();

        // Unauthenticated checks
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/cart")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/orders/my")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/inventory")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/dashboard/summary")).StatusCode);

        // Register & login as Customer
        var customerEmail = $"rbac-{Guid.NewGuid():N}@test.com";
        var registerResponse = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequestDto
        {
            FullName = "RBAC Customer",
            Email = customerEmail,
            Password = "Password123!"
        });
        Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);

        var customerToken = await LoginAsync(client, customerEmail, "Password123!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);

        // Customer blocked from Admin endpoints
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/inventory")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/dashboard/summary")).StatusCode);

        // Admin blocked from Customer cart endpoint
        var adminToken = await LoginAsync(client, "admin@integration.test", "AdminPass123!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/cart")).StatusCode);
    }

    [Fact]
    public async Task FullEcommerceWorkflow_CatalogCartCheckoutCancelInventoryAndDashboard_WorksEndToEnd()
    {
        using var adminClient = _factory.CreateClient();
        var adminToken = await LoginAsync(adminClient, "admin@integration.test", "AdminPass123!");
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

        // 1. Admin creates category & product with initial stock
        var categoryRes = await adminClient.PostAsJsonAsync("/api/categories", new CreateCategoryDto
        {
            CategoryName = $"Laptops-{Guid.NewGuid():N}"[..20],
            Description = "Portable computers",
            IsActive = true
        });
        Assert.Equal(HttpStatusCode.Created, categoryRes.StatusCode);
        var category = await categoryRes.Content.ReadFromJsonAsync<CategoryResponseDto>();
        Assert.NotNull(category);

        var productName = $"ProBook-{Guid.NewGuid():N}"[..18];
        var productRes = await adminClient.PostAsJsonAsync("/api/products", new CreateProductDto
        {
            ProductName = productName,
            Description = "Developer laptop",
            Price = 75000m,
            CategoryId = category.CategoryId,
            IsActive = true,
            StockQuantity = 5
        });
        Assert.Equal(HttpStatusCode.Created, productRes.StatusCode);
        var product = await productRes.Content.ReadFromJsonAsync<ProductResponseDto>();
        Assert.NotNull(product);
        Assert.Equal(5, product.StockQuantity);

        // 2. Public catalog search, filtering & pagination
        using var customerClient = _factory.CreateClient();
        var searchRes = await customerClient.GetAsync(
            $"/api/products?search={productName}&categoryId={category.CategoryId}&minPrice=50000&maxPrice=90000&pageNumber=1&pageSize=5&sortBy=price&sortOrder=asc");
        Assert.Equal(HttpStatusCode.OK, searchRes.StatusCode);
        var paged = await searchRes.Content.ReadFromJsonAsync<PagedResultDto<ProductResponseDto>>();
        Assert.NotNull(paged);
        Assert.Single(paged.Items);
        Assert.Equal(1, paged.TotalRecords);

        // 3. Customer registers, logs in, and manages cart
        var customerEmail = $"buyer-{Guid.NewGuid():N}@test.com";
        await customerClient.PostAsJsonAsync("/api/auth/register", new RegisterRequestDto
        {
            FullName = "EndToEnd Buyer",
            Email = customerEmail,
            Password = "Password123!"
        });
        var customerToken = await LoginAsync(customerClient, customerEmail, "Password123!");
        customerClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);

        var addCartRes = await customerClient.PostAsJsonAsync("/api/cart/items", new AddCartItemDto
        {
            ProductId = product.ProductId,
            Quantity = 2
        });
        Assert.Equal(HttpStatusCode.Created, addCartRes.StatusCode);
        var cart = await addCartRes.Content.ReadFromJsonAsync<CartResponseDto>();
        Assert.NotNull(cart);
        Assert.Equal(150000m, cart.TotalAmount);

        // 4. Valid checkout places order, clears cart, and deducts stock
        var checkoutRes = await customerClient.PostAsJsonAsync("/api/orders/checkout", new CheckoutRequestDto
        {
            ShippingFullName = "EndToEnd Buyer",
            ShippingAddress = "101 Tech Park",
            ShippingCity = "Bengaluru",
            ShippingPostalCode = "560001",
            ShippingPhone = "9876543210",
            PaymentMethod = PaymentMethod.Upi,
            UpiId = "buyer@upi",
            DeliveryInstructions = new List<string> { "Call at gate" }
        });
        Assert.Equal(HttpStatusCode.Created, checkoutRes.StatusCode);
        var order = await checkoutRes.Content.ReadFromJsonAsync<OrderResponseDto>();
        Assert.NotNull(order);
        Assert.Equal("Confirmed", order.Status);
        Assert.Equal(150000m, order.TotalAmount);
        Assert.Equal("Successful", order.Payment?.PaymentStatus);

        var postCheckoutCart = await customerClient.GetFromJsonAsync<CartResponseDto>("/api/cart");
        Assert.NotNull(postCheckoutCart);
        Assert.Empty(postCheckoutCart.Items);

        // 6. Admin verifies inventory deducted to 3 and adjusts stock by +2
        var invItem = await adminClient.GetFromJsonAsync<InventoryResponseDto>(
            $"/api/inventory/product/{product.ProductId}");
        Assert.NotNull(invItem);
        Assert.Equal(3, invItem.StockQuantity);

        var adjustRes = await adminClient.PatchAsJsonAsync(
            $"/api/inventory/product/{product.ProductId}/adjust",
            new AdjustStockDto { QuantityChange = 2, Reason = "Restock" });
        Assert.Equal(HttpStatusCode.OK, adjustRes.StatusCode);
        var adjustedInv = await adjustRes.Content.ReadFromJsonAsync<InventoryResponseDto>();
        Assert.Equal(5, adjustedInv!.StockQuantity);

        // 7. Admin verifies dashboard summary reflects order & revenue
        var dashboard = await adminClient.GetFromJsonAsync<DashboardSummaryDto>("/api/dashboard/summary");
        Assert.NotNull(dashboard);
        Assert.True(dashboard.TotalOrders >= 1);
        Assert.True(dashboard.TotalRevenue >= 150000m);

        // 8. Customer cancels order and receives refund + stock restored
        var cancelRes = await customerClient.PostAsync($"/api/orders/{order.OrderId}/cancel", null);
        Assert.Equal(HttpStatusCode.OK, cancelRes.StatusCode);
        var cancelled = await cancelRes.Content.ReadFromJsonAsync<OrderResponseDto>();
        Assert.Equal("Cancelled", cancelled!.Status);
        Assert.Equal("Refunded", cancelled.Payment!.PaymentStatus);

        var restoredInv = await adminClient.GetFromJsonAsync<InventoryResponseDto>(
            $"/api/inventory/product/{product.ProductId}");
        Assert.Equal(7, restoredInv!.StockQuantity);
    }

    [Fact]
    public async Task Checkout_WhenPaymentFails_ReturnsBadRequestAndPreservesCart()
    {
        using var adminClient = _factory.CreateClient();
        var adminToken = await LoginAsync(adminClient, "admin@integration.test", "AdminPass123!");
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

        var catRes = await adminClient.PostAsJsonAsync("/api/categories", new CreateCategoryDto
        {
            CategoryName = $"FailCat-{Guid.NewGuid():N}"[..18],
            IsActive = true
        });
        var category = await catRes.Content.ReadFromJsonAsync<CategoryResponseDto>();

        var prodRes = await adminClient.PostAsJsonAsync("/api/products", new CreateProductDto
        {
            ProductName = "Gateway Test Item",
            Price = 1000m,
            CategoryId = category!.CategoryId,
            IsActive = true,
            StockQuantity = 5
        });
        var product = await prodRes.Content.ReadFromJsonAsync<ProductResponseDto>();

        using var customerClient = _factory.CreateClient();
        var email = $"failbuyer-{Guid.NewGuid():N}@test.com";
        await customerClient.PostAsJsonAsync("/api/auth/register", new RegisterRequestDto
        {
            FullName = "Fail Buyer",
            Email = email,
            Password = "Password123!"
        });
        var token = await LoginAsync(customerClient, email, "Password123!");
        customerClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        await customerClient.PostAsJsonAsync("/api/cart/items", new AddCartItemDto
        {
            ProductId = product!.ProductId,
            Quantity = 1
        });

        var failedRes = await customerClient.PostAsJsonAsync("/api/orders/checkout", new CheckoutRequestDto
        {
            ShippingFullName = "Fail Buyer",
            ShippingAddress = "101 Tech Park",
            ShippingCity = "Bengaluru",
            ShippingPostalCode = "560001",
            ShippingPhone = "9876543210",
            PaymentMethod = PaymentMethod.Upi,
            UpiId = "buyer@upi",
            SimulatePaymentFailure = true
        });

        Assert.Equal(HttpStatusCode.BadRequest, failedRes.StatusCode);

        var cart = await customerClient.GetFromJsonAsync<CartResponseDto>("/api/cart");
        Assert.NotNull(cart);
        Assert.Single(cart.Items);
    }
}

using ECommerce.Api.DTOs.Orders;
using ECommerce.Api.Models;
using ECommerce.Api.Repositories.Interfaces;
using ECommerce.Api.Services;
using Moq;

namespace ECommerce.UnitTests.Services;

public class OrderServiceTests
{
    private readonly Mock<IOrderRepository> _orderRepositoryMock;
    private readonly Mock<ICartRepository> _cartRepositoryMock;
    private readonly Mock<IOrderTransaction> _transactionMock;
    private readonly OrderService _orderService;

    public OrderServiceTests()
    {
        _orderRepositoryMock = new Mock<IOrderRepository>();
        _cartRepositoryMock = new Mock<ICartRepository>();
        _transactionMock = new Mock<IOrderTransaction>();

        _orderRepositoryMock
            .Setup(r => r.BeginTransactionAsync())
            .ReturnsAsync(_transactionMock.Object);

        _orderService = new OrderService(
            _orderRepositoryMock.Object,
            _cartRepositoryMock.Object);
    }

    private static Product CreateProduct(
        int productId,
        string name,
        decimal price,
        int stockQuantity,
        bool isActive = true,
        bool isCategoryActive = true)
    {
        return new Product
        {
            ProductId = productId,
            ProductName = name,
            Price = price,
            IsActive = isActive,
            CategoryId = 1,
            Category = new Category
            {
                CategoryId = 1,
                CategoryName = "Electronics",
                IsActive = isCategoryActive
            },
            Inventory = new Inventory
            {
                InventoryId = productId,
                ProductId = productId,
                StockQuantity = stockQuantity,
                ReorderLevel = 2
            }
        };
    }

    private static CheckoutRequestDto CreateCheckoutDto(
        PaymentMethod paymentMethod = PaymentMethod.Upi,
        bool simulateFailure = false)
    {
        return new CheckoutRequestDto
        {
            ShippingFullName = "Arjhun Tester",
            ShippingAddress = "42 MG Road, Indiranagar",
            ShippingCity = "Bengaluru",
            ShippingPostalCode = "560038",
            ShippingPhone = "9876543210",
            PaymentMethod = paymentMethod,
            UpiId = paymentMethod == PaymentMethod.Upi ? "arjhun@upi" : null,
            CardLastFour = paymentMethod == PaymentMethod.Card ? "4242" : null,
            SimulatePaymentFailure = simulateFailure,
            DeliveryInstructions = new List<string> { "Leave at security", "Call on arrival" }
        };
    }

    [Fact]
    public async Task CheckoutAsync_WithValidCartAndUpi_CalculatesTotalsDeductsStockClearsCartAndCommits()
    {
        // Arrange
        var p1 = CreateProduct(1, "Laptop", 50000m, stockQuantity: 5);
        var p2 = CreateProduct(2, "Mouse", 1500m, stockQuantity: 10);

        var cart = new Cart
        {
            CartId = 10,
            UserId = 7,
            CartItems = new List<CartItem>
            {
                new() { CartItemId = 1, CartId = 10, ProductId = 1, Quantity = 1, Product = p1 },
                new() { CartItemId = 2, CartId = 10, ProductId = 2, Quantity = 2, Product = p2 }
            }
        };

        Order? savedOrder = null;

        _cartRepositoryMock.Setup(r => r.GetByUserIdAsync(7)).ReturnsAsync(cart);
        _orderRepositoryMock
            .Setup(r => r.CreateOrderAsync(It.IsAny<Order>()))
            .Callback<Order>(o =>
            {
                o.OrderId = 101;
                savedOrder = o;
            })
            .ReturnsAsync(() => savedOrder!);
        _orderRepositoryMock
            .Setup(r => r.GetByIdAsync(101))
            .ReturnsAsync(() => savedOrder);

        // Act
        var result = await _orderService.CheckoutAsync(7, CreateCheckoutDto(PaymentMethod.Upi));

        // Assert - Server-side total calculation (50000*1 + 1500*2 = 53000)
        Assert.Equal(101, result.OrderId);
        Assert.Equal(53000m, result.TotalAmount);
        Assert.Equal("Confirmed", result.Status);
        Assert.Equal("Leave at security | Call on arrival", result.Notes);
        Assert.Equal(2, result.Items.Count);
        Assert.NotNull(result.Payment);
        Assert.Equal("Upi", result.Payment.PaymentMethod);
        Assert.Equal("Successful", result.Payment.PaymentStatus);
        Assert.StartsWith("UPI-101-", result.Payment.TransactionReference);

        // Stock deducted
        Assert.Equal(4, p1.Inventory!.StockQuantity);
        Assert.Equal(8, p2.Inventory!.StockQuantity);

        // Cart cleared & transaction committed
        _cartRepositoryMock.Verify(r => r.ClearCartAsync(cart), Times.Once);
        _transactionMock.Verify(t => t.CommitAsync(), Times.Once);
        _transactionMock.Verify(t => t.RollbackAsync(), Times.Never);
    }

    [Fact]
    public async Task CheckoutAsync_WithCashOnDelivery_SetsPaymentStatusPending()
    {
        var p1 = CreateProduct(1, "Keyboard", 2500m, stockQuantity: 4);
        var cart = new Cart
        {
            CartId = 1,
            UserId = 5,
            CartItems = new List<CartItem>
            {
                new() { CartItemId = 1, CartId = 1, ProductId = 1, Quantity = 2, Product = p1 }
            }
        };

        Order? savedOrder = null;
        _cartRepositoryMock.Setup(r => r.GetByUserIdAsync(5)).ReturnsAsync(cart);
        _orderRepositoryMock
            .Setup(r => r.CreateOrderAsync(It.IsAny<Order>()))
            .Callback<Order>(o => { o.OrderId = 55; savedOrder = o; })
            .ReturnsAsync(() => savedOrder!);
        _orderRepositoryMock.Setup(r => r.GetByIdAsync(55)).ReturnsAsync(() => savedOrder);

        var result = await _orderService.CheckoutAsync(5, CreateCheckoutDto(PaymentMethod.CashOnDelivery));

        Assert.Equal(5000m, result.TotalAmount);
        Assert.Equal("Confirmed", result.Status);
        Assert.Equal("CashOnDelivery", result.Payment!.PaymentMethod);
        Assert.Equal("Pending", result.Payment.PaymentStatus);
        Assert.Null(result.Payment.PaymentDate);
    }

    [Fact]
    public async Task CheckoutAsync_WhenCartIsEmpty_ThrowsAndDoesNotStartTransaction()
    {
        _cartRepositoryMock.Setup(r => r.GetByUserIdAsync(5)).ReturnsAsync(new Cart
        {
            CartId = 1,
            UserId = 5,
            CartItems = new List<CartItem>()
        });

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _orderService.CheckoutAsync(5, CreateCheckoutDto()));

        _orderRepositoryMock.Verify(r => r.BeginTransactionAsync(), Times.Never);
    }

    [Fact]
    public async Task CheckoutAsync_WhenPaymentSimulationFails_RollsBackTransactionAndPreservesCart()
    {
        var p1 = CreateProduct(1, "Phone", 20000m, stockQuantity: 5);
        var cart = new Cart
        {
            CartId = 1,
            UserId = 7,
            CartItems = new List<CartItem>
            {
                new() { CartItemId = 1, CartId = 1, ProductId = 1, Quantity = 1, Product = p1 }
            }
        };

        Order? savedOrder = null;
        _cartRepositoryMock.Setup(r => r.GetByUserIdAsync(7)).ReturnsAsync(cart);
        _orderRepositoryMock
            .Setup(r => r.CreateOrderAsync(It.IsAny<Order>()))
            .Callback<Order>(o => { o.OrderId = 77; savedOrder = o; })
            .ReturnsAsync(() => savedOrder!);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _orderService.CheckoutAsync(7, CreateCheckoutDto(PaymentMethod.Card, simulateFailure: true)));

        Assert.Contains("rolled back", ex.Message, StringComparison.OrdinalIgnoreCase);
        _transactionMock.Verify(t => t.RollbackAsync(), Times.Once);
        _transactionMock.Verify(t => t.CommitAsync(), Times.Never);
        _cartRepositoryMock.Verify(r => r.ClearCartAsync(It.IsAny<Cart>()), Times.Never);
    }

    [Fact]
    public async Task CheckoutAsync_WhenInsufficientStock_RollsBackTransaction()
    {
        var p1 = CreateProduct(1, "Tablet", 15000m, stockQuantity: 1);
        var cart = new Cart
        {
            CartId = 1,
            UserId = 7,
            CartItems = new List<CartItem>
            {
                new() { CartItemId = 1, CartId = 1, ProductId = 1, Quantity = 3, Product = p1 }
            }
        };

        _cartRepositoryMock.Setup(r => r.GetByUserIdAsync(7)).ReturnsAsync(cart);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _orderService.CheckoutAsync(7, CreateCheckoutDto()));

        Assert.Contains("Insufficient stock", ex.Message);
        _transactionMock.Verify(t => t.RollbackAsync(), Times.Once);
        _transactionMock.Verify(t => t.CommitAsync(), Times.Never);
    }

    [Fact]
    public async Task CheckoutAsync_WhenProductInactive_RollsBackTransaction()
    {
        var p1 = CreateProduct(1, "Old Gadget", 1000m, stockQuantity: 5, isActive: false);
        var cart = new Cart
        {
            CartId = 1,
            UserId = 7,
            CartItems = new List<CartItem>
            {
                new() { CartItemId = 1, CartId = 1, ProductId = 1, Quantity = 1, Product = p1 }
            }
        };

        _cartRepositoryMock.Setup(r => r.GetByUserIdAsync(7)).ReturnsAsync(cart);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _orderService.CheckoutAsync(7, CreateCheckoutDto()));

        _transactionMock.Verify(t => t.RollbackAsync(), Times.Once);
        _transactionMock.Verify(t => t.CommitAsync(), Times.Never);
    }

    [Fact]
    public async Task CheckoutAsync_WhenRepositoryThrowsDuringSave_RollsBackTransaction()
    {
        var p1 = CreateProduct(1, "Headphones", 3000m, stockQuantity: 5);
        var cart = new Cart
        {
            CartId = 1,
            UserId = 7,
            CartItems = new List<CartItem>
            {
                new() { CartItemId = 1, CartId = 1, ProductId = 1, Quantity = 1, Product = p1 }
            }
        };

        _cartRepositoryMock.Setup(r => r.GetByUserIdAsync(7)).ReturnsAsync(cart);
        _orderRepositoryMock
            .Setup(r => r.CreateOrderAsync(It.IsAny<Order>()))
            .ThrowsAsync(new Exception("Database write failure"));

        await Assert.ThrowsAsync<Exception>(
            () => _orderService.CheckoutAsync(7, CreateCheckoutDto()));

        _transactionMock.Verify(t => t.RollbackAsync(), Times.Once);
        _transactionMock.Verify(t => t.CommitAsync(), Times.Never);
    }

    [Fact]
    public async Task CheckoutAsync_WithMissingUpiId_ThrowsInvalidOperationException()
    {
        var dto = CreateCheckoutDto(PaymentMethod.Upi);
        dto.UpiId = "invalid-upi";

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _orderService.CheckoutAsync(7, dto));
    }

    [Fact]
    public async Task CheckoutAsync_WithInvalidCardLastFour_ThrowsInvalidOperationException()
    {
        var dto = CreateCheckoutDto(PaymentMethod.Card);
        dto.CardLastFour = "12";

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _orderService.CheckoutAsync(7, dto));
    }

    [Fact]
    public async Task GetOrderByIdAsync_WhenDifferentCustomer_ThrowsUnauthorizedAccessException()
    {
        _orderRepositoryMock
            .Setup(r => r.GetByIdAsync(10))
            .ReturnsAsync(new Order { OrderId = 10, UserId = 99 });

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _orderService.GetOrderByIdAsync(7, 10, isAdmin: false));
    }

    [Fact]
    public async Task CancelOrderAsync_WhenConfirmed_RestoresStockRefundsPaymentAndCommits()
    {
        var p1 = CreateProduct(1, "Laptop", 50000m, stockQuantity: 3);
        var order = new Order
        {
            OrderId = 20,
            UserId = 7,
            Status = OrderStatus.Confirmed,
            TotalAmount = 100000m,
            OrderItems = new List<OrderItem>
            {
                new() { OrderItemId = 1, ProductId = 1, Quantity = 2, UnitPrice = 50000m, Product = p1 }
            },
            Payment = new Payment
            {
                PaymentId = 5,
                OrderId = 20,
                Amount = 100000m,
                PaymentMethod = PaymentMethod.Card,
                PaymentStatus = PaymentStatus.Successful
            }
        };

        _orderRepositoryMock.Setup(r => r.GetByIdAsync(20)).ReturnsAsync(order);

        var result = await _orderService.CancelOrderAsync(7, 20);

        Assert.Equal("Cancelled", result.Status);
        Assert.Equal("Refunded", result.Payment!.PaymentStatus);
        Assert.Equal(5, p1.Inventory!.StockQuantity);
        _transactionMock.Verify(t => t.CommitAsync(), Times.Once);
        _transactionMock.Verify(t => t.RollbackAsync(), Times.Never);
    }

    [Theory]
    [InlineData(OrderStatus.Shipped)]
    [InlineData(OrderStatus.Delivered)]
    [InlineData(OrderStatus.Cancelled)]
    public async Task CancelOrderAsync_WhenNotCancellable_ThrowsInvalidOperationException(OrderStatus status)
    {
        _orderRepositoryMock
            .Setup(r => r.GetByIdAsync(20))
            .ReturnsAsync(new Order
            {
                OrderId = 20,
                UserId = 7,
                Status = status
            });

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _orderService.CancelOrderAsync(7, 20));
    }

    [Fact]
    public async Task UpdateOrderStatusAsync_WhenDeliveredCod_MarksPaymentSuccessful()
    {
        var order = new Order
        {
            OrderId = 30,
            UserId = 7,
            Status = OrderStatus.Shipped,
            TotalAmount = 1500m,
            Payment = new Payment
            {
                PaymentId = 8,
                OrderId = 30,
                Amount = 1500m,
                PaymentMethod = PaymentMethod.CashOnDelivery,
                PaymentStatus = PaymentStatus.Pending
            }
        };

        _orderRepositoryMock.Setup(r => r.GetByIdAsync(30)).ReturnsAsync(order);

        var result = await _orderService.UpdateOrderStatusAsync(30, new UpdateOrderStatusDto
        {
            Status = OrderStatus.Delivered
        });

        Assert.Equal("Delivered", result.Status);
        Assert.Equal("Successful", result.Payment!.PaymentStatus);
        Assert.NotNull(result.Payment.PaymentDate);
    }

    [Fact]
    public async Task UpdateOrderStatusAsync_WithInvalidTransition_ThrowsInvalidOperationException()
    {
        _orderRepositoryMock
            .Setup(r => r.GetByIdAsync(30))
            .ReturnsAsync(new Order
            {
                OrderId = 30,
                UserId = 7,
                Status = OrderStatus.Pending
            });

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _orderService.UpdateOrderStatusAsync(30, new UpdateOrderStatusDto
            {
                Status = OrderStatus.Delivered
            }));
    }
}

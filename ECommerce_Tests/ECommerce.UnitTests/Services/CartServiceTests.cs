using ECommerce.Api.DTOs.Cart;
using ECommerce.Api.Models;
using ECommerce.Api.Repositories.Interfaces;
using ECommerce.Api.Services;
using Moq;

namespace ECommerce.UnitTests.Services;

public class CartServiceTests
{
    private readonly Mock<ICartRepository> _cartRepositoryMock;
    private readonly Mock<IProductRepository> _productRepositoryMock;
    private readonly CartService _cartService;

    public CartServiceTests()
    {
        _cartRepositoryMock = new Mock<ICartRepository>();
        _productRepositoryMock = new Mock<IProductRepository>();

        _cartService = new CartService(
            _cartRepositoryMock.Object,
            _productRepositoryMock.Object);
    }

    private static Product CreateProduct(
        int productId = 1,
        decimal price = 1500m,
        int stockQuantity = 5,
        bool isActive = true,
        bool isCategoryActive = true)
    {
        return new Product
        {
            ProductId = productId,
            ProductName = $"Product {productId}",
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
                ReorderLevel = 1
            }
        };
    }

    [Fact]
    public async Task GetCartAsync_WhenCartDoesNotExist_ReturnsEmptyCart()
    {
        // Arrange
        _cartRepositoryMock
            .Setup(r => r.GetByUserIdAsync(10))
            .ReturnsAsync((Cart?)null);

        // Act
        var result = await _cartService.GetCartAsync(10);

        // Assert
        Assert.Equal(10, result.UserId);
        Assert.Empty(result.Items);
        Assert.Equal(0, result.TotalItems);
        Assert.Equal(0m, result.TotalAmount);
    }

    [Fact]
    public async Task GetCartAsync_WhenCartHasItems_CalculatesSubtotalsAndTotals()
    {
        // Arrange
        var product1 = CreateProduct(1, 500m, 10);
        var product2 = CreateProduct(2, 1250m, 4);

        var cart = new Cart
        {
            CartId = 100,
            UserId = 10,
            CartItems = new List<CartItem>
            {
                new() { CartItemId = 1, CartId = 100, ProductId = 1, Quantity = 2, Product = product1 },
                new() { CartItemId = 2, CartId = 100, ProductId = 2, Quantity = 3, Product = product2 }
            }
        };

        _cartRepositoryMock
            .Setup(r => r.GetByUserIdAsync(10))
            .ReturnsAsync(cart);

        // Act
        var result = await _cartService.GetCartAsync(10);

        // Assert
        Assert.Equal(2, result.Items.Count);
        Assert.Equal(1000m, result.Items[0].Subtotal);
        Assert.Equal(3750m, result.Items[1].Subtotal);
        Assert.Equal(5, result.TotalItems);
        Assert.Equal(4750m, result.TotalAmount);
    }

    [Fact]
    public async Task AddItemAsync_WhenCartDoesNotExist_CreatesCartAndAddsItem()
    {
        // Arrange
        var product = CreateProduct(1, 999m, 5);
        var createdCart = new Cart { CartId = 50, UserId = 7, CartItems = new List<CartItem>() };
        Cart? returnedCart = null;

        _productRepositoryMock
            .Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(product);

        _cartRepositoryMock
            .Setup(r => r.GetByUserIdAsync(7))
            .ReturnsAsync(() => returnedCart);

        _cartRepositoryMock
            .Setup(r => r.CreateAsync(It.IsAny<Cart>()))
            .Callback<Cart>(c =>
            {
                c.CartId = createdCart.CartId;
                returnedCart = c;
            })
            .ReturnsAsync(() => createdCart);

        _cartRepositoryMock
            .Setup(r => r.GetCartItemByCartAndProductAsync(50, 1))
            .ReturnsAsync((CartItem?)null);

        _cartRepositoryMock
            .Setup(r => r.AddCartItemAsync(It.IsAny<CartItem>()))
            .Callback<CartItem>(ci =>
            {
                ci.CartItemId = 11;
                ci.Product = product;
                createdCart.CartItems.Add(ci);
                returnedCart = createdCart;
            })
            .Returns(Task.CompletedTask);

        // Act
        var result = await _cartService.AddItemAsync(7, new AddCartItemDto { ProductId = 1, Quantity = 2 });

        // Assert
        Assert.Single(result.Items);
        Assert.Equal(2, result.TotalItems);
        Assert.Equal(1998m, result.TotalAmount);

        _cartRepositoryMock.Verify(r => r.CreateAsync(It.IsAny<Cart>()), Times.Once);
        _cartRepositoryMock.Verify(r => r.AddCartItemAsync(It.IsAny<CartItem>()), Times.Once);
    }

    [Fact]
    public async Task AddItemAsync_WhenProductAlreadyInCart_IncrementsQuantityInsteadOfDuplicating()
    {
        // Arrange
        var product = CreateProduct(1, 500m, 10);
        var existingItem = new CartItem
        {
            CartItemId = 5,
            CartId = 20,
            ProductId = 1,
            Quantity = 2,
            Product = product
        };
        var cart = new Cart
        {
            CartId = 20,
            UserId = 7,
            CartItems = new List<CartItem> { existingItem }
        };

        _productRepositoryMock
            .Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(product);

        _cartRepositoryMock
            .Setup(r => r.GetByUserIdAsync(7))
            .ReturnsAsync(cart);

        _cartRepositoryMock
            .Setup(r => r.GetCartItemByCartAndProductAsync(20, 1))
            .ReturnsAsync(existingItem);

        // Act
        var result = await _cartService.AddItemAsync(7, new AddCartItemDto { ProductId = 1, Quantity = 3 });

        // Assert
        Assert.Single(result.Items);
        Assert.Equal(5, result.Items[0].Quantity);
        Assert.Equal(2500m, result.TotalAmount);

        _cartRepositoryMock.Verify(r => r.AddCartItemAsync(It.IsAny<CartItem>()), Times.Never);
        _cartRepositoryMock.Verify(r => r.UpdateCartItemAsync(existingItem), Times.Once);
    }

    [Fact]
    public async Task AddItemAsync_WhenProductNotFound_ThrowsKeyNotFoundException()
    {
        _productRepositoryMock
            .Setup(r => r.GetByIdAsync(999))
            .ReturnsAsync((Product?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => _cartService.AddItemAsync(1, new AddCartItemDto { ProductId = 999, Quantity = 1 }));
    }

    [Fact]
    public async Task AddItemAsync_WhenProductIsInactive_ThrowsInvalidOperationException()
    {
        var inactiveProduct = CreateProduct(1, 500m, 10, isActive: false);

        _productRepositoryMock
            .Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(inactiveProduct);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _cartService.AddItemAsync(1, new AddCartItemDto { ProductId = 1, Quantity = 1 }));
    }

    [Fact]
    public async Task AddItemAsync_WhenOutOfStock_ThrowsInvalidOperationException()
    {
        var outOfStockProduct = CreateProduct(1, 500m, stockQuantity: 0);

        _productRepositoryMock
            .Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(outOfStockProduct);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _cartService.AddItemAsync(1, new AddCartItemDto { ProductId = 1, Quantity = 1 }));

        Assert.Equal("Product is out of stock.", ex.Message);
    }

    [Fact]
    public async Task AddItemAsync_WhenCombinedQuantityExceedsStock_ThrowsInvalidOperationException()
    {
        var product = CreateProduct(1, 500m, stockQuantity: 4);
        var existingItem = new CartItem
        {
            CartItemId = 5,
            CartId = 20,
            ProductId = 1,
            Quantity = 3,
            Product = product
        };
        var cart = new Cart
        {
            CartId = 20,
            UserId = 7,
            CartItems = new List<CartItem> { existingItem }
        };

        _productRepositoryMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(product);
        _cartRepositoryMock.Setup(r => r.GetByUserIdAsync(7)).ReturnsAsync(cart);
        _cartRepositoryMock.Setup(r => r.GetCartItemByCartAndProductAsync(20, 1)).ReturnsAsync(existingItem);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _cartService.AddItemAsync(7, new AddCartItemDto { ProductId = 1, Quantity = 2 }));

        Assert.Equal("Only 4 unit(s) available in stock.", ex.Message);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(-1, 1)]
    [InlineData(1, 0)]
    [InlineData(1, -2)]
    public async Task AddItemAsync_WithInvalidProductIdOrQuantity_ThrowsArgumentException(
        int productId,
        int quantity)
    {
        await Assert.ThrowsAsync<ArgumentException>(
            () => _cartService.AddItemAsync(1, new AddCartItemDto
            {
                ProductId = productId,
                Quantity = quantity
            }));
    }

    [Fact]
    public async Task UpdateItemQuantityAsync_WhenValid_UpdatesQuantityAndTotals()
    {
        var product = CreateProduct(1, 300m, stockQuantity: 10);
        var cart = new Cart { CartId = 20, UserId = 7, CartItems = new List<CartItem>() };
        var cartItem = new CartItem
        {
            CartItemId = 5,
            CartId = 20,
            ProductId = 1,
            Quantity = 2,
            Cart = cart,
            Product = product
        };
        cart.CartItems.Add(cartItem);

        _cartRepositoryMock.Setup(r => r.GetCartItemByIdAsync(5)).ReturnsAsync(cartItem);
        _cartRepositoryMock.Setup(r => r.GetByUserIdAsync(7)).ReturnsAsync(cart);

        var result = await _cartService.UpdateItemQuantityAsync(7, 5, new UpdateCartItemDto { Quantity = 6 });

        Assert.Equal(6, result.Items[0].Quantity);
        Assert.Equal(1800m, result.TotalAmount);
        _cartRepositoryMock.Verify(r => r.UpdateCartItemAsync(cartItem), Times.Once);
    }

    [Fact]
    public async Task UpdateItemQuantityAsync_WhenBelongsToAnotherUser_ThrowsUnauthorizedAccessException()
    {
        var product = CreateProduct(1, 300m, stockQuantity: 10);
        var cartItem = new CartItem
        {
            CartItemId = 5,
            CartId = 20,
            ProductId = 1,
            Quantity = 2,
            Cart = new Cart { CartId = 20, UserId = 99 },
            Product = product
        };

        _cartRepositoryMock.Setup(r => r.GetCartItemByIdAsync(5)).ReturnsAsync(cartItem);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _cartService.UpdateItemQuantityAsync(7, 5, new UpdateCartItemDto { Quantity = 3 }));
    }

    [Fact]
    public async Task UpdateItemQuantityAsync_WhenExceedsStock_ThrowsInvalidOperationException()
    {
        var product = CreateProduct(1, 300m, stockQuantity: 3);
        var cartItem = new CartItem
        {
            CartItemId = 5,
            CartId = 20,
            ProductId = 1,
            Quantity = 2,
            Cart = new Cart { CartId = 20, UserId = 7 },
            Product = product
        };

        _cartRepositoryMock.Setup(r => r.GetCartItemByIdAsync(5)).ReturnsAsync(cartItem);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _cartService.UpdateItemQuantityAsync(7, 5, new UpdateCartItemDto { Quantity = 4 }));
    }

    [Fact]
    public async Task UpdateItemQuantityAsync_WhenQuantityInvalid_ThrowsArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(
            () => _cartService.UpdateItemQuantityAsync(7, 5, new UpdateCartItemDto { Quantity = 0 }));
    }

    [Fact]
    public async Task RemoveItemAsync_WhenValid_RemovesItemAndReturnsUpdatedCart()
    {
        var product = CreateProduct(1, 300m, stockQuantity: 10);
        var cart = new Cart { CartId = 20, UserId = 7, CartItems = new List<CartItem>() };
        var cartItem = new CartItem
        {
            CartItemId = 5,
            CartId = 20,
            ProductId = 1,
            Quantity = 2,
            Cart = cart,
            Product = product
        };
        cart.CartItems.Add(cartItem);

        _cartRepositoryMock.Setup(r => r.GetCartItemByIdAsync(5)).ReturnsAsync(cartItem);
        _cartRepositoryMock
            .Setup(r => r.RemoveCartItemAsync(cartItem))
            .Callback<CartItem>(ci => cart.CartItems.Remove(ci))
            .Returns(Task.CompletedTask);
        _cartRepositoryMock.Setup(r => r.GetByUserIdAsync(7)).ReturnsAsync(cart);

        var result = await _cartService.RemoveItemAsync(7, 5);

        Assert.Empty(result.Items);
        Assert.Equal(0, result.TotalItems);
        Assert.Equal(0m, result.TotalAmount);
    }

    [Fact]
    public async Task RemoveItemAsync_WhenItemNotFound_ThrowsKeyNotFoundException()
    {
        _cartRepositoryMock.Setup(r => r.GetCartItemByIdAsync(99)).ReturnsAsync((CartItem?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => _cartService.RemoveItemAsync(7, 99));
    }

    [Fact]
    public async Task RemoveItemAsync_WhenBelongsToAnotherUser_ThrowsUnauthorizedAccessException()
    {
        var cartItem = new CartItem
        {
            CartItemId = 5,
            CartId = 20,
            ProductId = 1,
            Quantity = 2,
            Cart = new Cart { CartId = 20, UserId = 99 }
        };

        _cartRepositoryMock.Setup(r => r.GetCartItemByIdAsync(5)).ReturnsAsync(cartItem);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _cartService.RemoveItemAsync(7, 5));
    }
}

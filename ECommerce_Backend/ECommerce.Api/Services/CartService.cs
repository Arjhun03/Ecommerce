using ECommerce.Api.DTOs.Cart;
using ECommerce.Api.Models;
using ECommerce.Api.Repositories.Interfaces;
using ECommerce.Api.Services.Interfaces;

namespace ECommerce.Api.Services;

public class CartService : ICartService
{
    private readonly ICartRepository _cartRepository;
    private readonly IProductRepository _productRepository;

    public CartService(
        ICartRepository cartRepository,
        IProductRepository productRepository)
    {
        _cartRepository = cartRepository;
        _productRepository = productRepository;
    }

    public async Task<CartResponseDto> GetCartAsync(int userId)
    {
        if (userId <= 0)
        {
            throw new ArgumentException("Invalid user ID.");
        }

        var cart = await _cartRepository.GetByUserIdAsync(userId);

        if (cart == null)
        {
            return new CartResponseDto
            {
                UserId = userId,
                Items = new List<CartItemResponseDto>(),
                TotalItems = 0,
                TotalAmount = 0m,
                UpdatedAt = DateTime.UtcNow
            };
        }

        return MapToResponse(cart);
    }

    public async Task<CartResponseDto> AddItemAsync(int userId, AddCartItemDto dto)
    {
        if (userId <= 0)
        {
            throw new ArgumentException("Invalid user ID.");
        }

        ArgumentNullException.ThrowIfNull(dto);

        if (dto.ProductId <= 0)
        {
            throw new ArgumentException("Product ID must be greater than zero.");
        }

        if (dto.Quantity <= 0)
        {
            throw new ArgumentException("Quantity must be at least 1.");
        }

        var product = await _productRepository.GetByIdAsync(dto.ProductId);

        if (product == null)
        {
            throw new KeyNotFoundException("Product not found.");
        }

        ValidateProductAvailability(product);

        var availableStock = product.Inventory?.StockQuantity ?? 0;

        if (availableStock <= 0)
        {
            throw new InvalidOperationException("Product is out of stock.");
        }

        var cart = await _cartRepository.GetByUserIdAsync(userId);

        if (cart == null)
        {
            cart = await _cartRepository.CreateAsync(new Cart
            {
                UserId = userId,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
        }

        var existingItem = await _cartRepository.GetCartItemByCartAndProductAsync(
            cart.CartId,
            dto.ProductId);

        if (existingItem != null)
        {
            var newQuantity = existingItem.Quantity + dto.Quantity;

            if (newQuantity > availableStock)
            {
                throw new InvalidOperationException(
                    $"Only {availableStock} unit(s) available in stock.");
            }

            existingItem.Quantity = newQuantity;
            await _cartRepository.UpdateCartItemAsync(existingItem);
        }
        else
        {
            if (dto.Quantity > availableStock)
            {
                throw new InvalidOperationException(
                    $"Only {availableStock} unit(s) available in stock.");
            }

            var newItem = new CartItem
            {
                CartId = cart.CartId,
                ProductId = dto.ProductId,
                Quantity = dto.Quantity
            };

            await _cartRepository.AddCartItemAsync(newItem);
        }

        cart.UpdatedAt = DateTime.UtcNow;
        await _cartRepository.UpdateCartAsync(cart);

        return await GetCartAsync(userId);
    }

    public async Task<CartResponseDto> UpdateItemQuantityAsync(
        int userId,
        int cartItemId,
        UpdateCartItemDto dto)
    {
        if (userId <= 0)
        {
            throw new ArgumentException("Invalid user ID.");
        }

        if (cartItemId <= 0)
        {
            throw new ArgumentException("Invalid cart item ID.");
        }

        ArgumentNullException.ThrowIfNull(dto);

        if (dto.Quantity <= 0)
        {
            throw new ArgumentException("Quantity must be at least 1.");
        }

        var cartItem = await _cartRepository.GetCartItemByIdAsync(cartItemId);

        if (cartItem == null)
        {
            throw new KeyNotFoundException("Cart item not found.");
        }

        if (cartItem.Cart.UserId != userId)
        {
            throw new UnauthorizedAccessException(
                "You are not authorized to modify this cart item.");
        }

        ValidateProductAvailability(cartItem.Product);

        var availableStock = cartItem.Product.Inventory?.StockQuantity ?? 0;

        if (availableStock <= 0)
        {
            throw new InvalidOperationException("Product is out of stock.");
        }

        if (dto.Quantity > availableStock)
        {
            throw new InvalidOperationException(
                $"Only {availableStock} unit(s) available in stock.");
        }

        cartItem.Quantity = dto.Quantity;
        await _cartRepository.UpdateCartItemAsync(cartItem);

        cartItem.Cart.UpdatedAt = DateTime.UtcNow;
        await _cartRepository.UpdateCartAsync(cartItem.Cart);

        return await GetCartAsync(userId);
    }

    public async Task<CartResponseDto> RemoveItemAsync(int userId, int cartItemId)
    {
        if (userId <= 0)
        {
            throw new ArgumentException("Invalid user ID.");
        }

        if (cartItemId <= 0)
        {
            throw new ArgumentException("Invalid cart item ID.");
        }

        var cartItem = await _cartRepository.GetCartItemByIdAsync(cartItemId);

        if (cartItem == null)
        {
            throw new KeyNotFoundException("Cart item not found.");
        }

        if (cartItem.Cart.UserId != userId)
        {
            throw new UnauthorizedAccessException(
                "You are not authorized to remove this cart item.");
        }

        var cart = cartItem.Cart;
        await _cartRepository.RemoveCartItemAsync(cartItem);

        cart.UpdatedAt = DateTime.UtcNow;
        await _cartRepository.UpdateCartAsync(cart);

        return await GetCartAsync(userId);
    }

    private static void ValidateProductAvailability(Product product)
    {
        if (!product.IsActive || (product.Category != null && !product.Category.IsActive))
        {
            throw new InvalidOperationException("Product is currently unavailable.");
        }
    }

    private static CartResponseDto MapToResponse(Cart cart)
    {
        var items = cart.CartItems
            .OrderBy(ci => ci.CartItemId)
            .Select(ci =>
            {
                var unitPrice = ci.Product.Price;
                var subtotal = unitPrice * ci.Quantity;

                return new CartItemResponseDto
                {
                    CartItemId = ci.CartItemId,
                    ProductId = ci.ProductId,
                    ProductName = ci.Product.ProductName,
                    ImageUrl = ci.Product.ImageUrl,
                    UnitPrice = unitPrice,
                    Quantity = ci.Quantity,
                    AvailableStock = ci.Product.Inventory?.StockQuantity ?? 0,
                    Subtotal = subtotal
                };
            })
            .ToList();

        return new CartResponseDto
        {
            CartId = cart.CartId,
            UserId = cart.UserId,
            Items = items,
            TotalItems = items.Sum(i => i.Quantity),
            TotalAmount = items.Sum(i => i.Subtotal),
            UpdatedAt = cart.UpdatedAt
        };
    }
}

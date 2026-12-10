using ECommerce.Api.Models;

namespace ECommerce.Api.Repositories.Interfaces;

public interface ICartRepository
{
    Task<Cart?> GetByUserIdAsync(int userId);

    Task<Cart> CreateAsync(Cart cart);

    Task<CartItem?> GetCartItemByIdAsync(int cartItemId);

    Task<CartItem?> GetCartItemByCartAndProductAsync(int cartId, int productId);

    Task AddCartItemAsync(CartItem item);

    Task UpdateCartItemAsync(CartItem item);

    Task RemoveCartItemAsync(CartItem item);

    Task ClearCartAsync(Cart cart);

    Task UpdateCartAsync(Cart cart);
}

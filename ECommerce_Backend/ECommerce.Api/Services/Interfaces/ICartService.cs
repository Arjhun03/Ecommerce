using ECommerce.Api.DTOs.Cart;

namespace ECommerce.Api.Services.Interfaces;

public interface ICartService
{
    Task<CartResponseDto> GetCartAsync(int userId);

    Task<CartResponseDto> AddItemAsync(int userId, AddCartItemDto dto);

    Task<CartResponseDto> UpdateItemQuantityAsync(int userId, int cartItemId, UpdateCartItemDto dto);

    Task<CartResponseDto> RemoveItemAsync(int userId, int cartItemId);
}

using ECommerce.Api.DTOs.Orders;

namespace ECommerce.Api.Services.Interfaces;

public interface IOrderService
{
    Task<OrderResponseDto> CheckoutAsync(int userId, CheckoutRequestDto dto);

    Task<List<OrderResponseDto>> GetMyOrdersAsync(int userId);

    Task<OrderResponseDto> GetOrderByIdAsync(int userId, int orderId, bool isAdmin = false);

    Task<OrderResponseDto> CancelOrderAsync(int userId, int orderId, bool isAdmin = false);

    Task<List<OrderResponseDto>> GetAllOrdersAsync();

    Task<OrderResponseDto> UpdateOrderStatusAsync(int orderId, UpdateOrderStatusDto dto);
}

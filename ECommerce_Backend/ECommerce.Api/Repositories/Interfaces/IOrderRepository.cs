using ECommerce.Api.Models;

namespace ECommerce.Api.Repositories.Interfaces;

public interface IOrderRepository
{
    Task<IOrderTransaction> BeginTransactionAsync();

    Task<Order> CreateOrderAsync(Order order);

    Task AddPaymentAsync(Payment payment);

    Task<Order?> GetByIdAsync(int orderId);

    Task<List<Order>> GetByUserIdAsync(int userId);

    Task<List<Order>> GetAllAsync();

    Task UpdateOrderAsync(Order order);

    Task SaveChangesAsync();
}

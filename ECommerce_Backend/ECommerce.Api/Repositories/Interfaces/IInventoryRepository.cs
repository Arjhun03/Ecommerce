using ECommerce.Api.Models;

namespace ECommerce.Api.Repositories.Interfaces;

public interface IInventoryRepository
{
    Task<List<Inventory>> GetAllAsync(bool lowStockOnly = false);

    Task<Inventory?> GetByProductIdAsync(int productId);

    Task<Inventory> CreateAsync(Inventory inventory);

    Task UpdateAsync(Inventory inventory);
}

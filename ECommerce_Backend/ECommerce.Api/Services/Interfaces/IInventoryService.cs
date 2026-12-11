using ECommerce.Api.DTOs.Inventory;

namespace ECommerce.Api.Services.Interfaces;

public interface IInventoryService
{
    Task<List<InventoryResponseDto>> GetAllAsync(bool lowStockOnly = false);

    Task<InventoryResponseDto> GetByProductIdAsync(int productId);

    Task<InventoryResponseDto> UpdateInventoryAsync(int productId, UpdateInventoryDto dto);

    Task<InventoryResponseDto> AdjustStockAsync(int productId, AdjustStockDto dto);
}

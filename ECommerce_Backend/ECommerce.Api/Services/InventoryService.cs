using ECommerce.Api.DTOs.Inventory;
using ECommerce.Api.Models;
using ECommerce.Api.Repositories.Interfaces;
using ECommerce.Api.Services.Interfaces;

namespace ECommerce.Api.Services;

public class InventoryService : IInventoryService
{
    private readonly IInventoryRepository _inventoryRepository;
    private readonly IProductRepository _productRepository;

    public InventoryService(
        IInventoryRepository inventoryRepository,
        IProductRepository productRepository)
    {
        _inventoryRepository = inventoryRepository;
        _productRepository = productRepository;
    }

    public async Task<List<InventoryResponseDto>> GetAllAsync(bool lowStockOnly = false)
    {
        var inventories = await _inventoryRepository.GetAllAsync(lowStockOnly);
        return inventories.Select(MapToResponse).ToList();
    }

    public async Task<InventoryResponseDto> GetByProductIdAsync(int productId)
    {
        if (productId <= 0)
        {
            throw new ArgumentException("Invalid product ID.");
        }

        var inventory = await _inventoryRepository.GetByProductIdAsync(productId);
        if (inventory != null)
        {
            return MapToResponse(inventory);
        }

        var product = await _productRepository.GetByIdAsync(productId);
        if (product == null)
        {
            throw new KeyNotFoundException("Product not found.");
        }

        return new InventoryResponseDto
        {
            InventoryId = 0,
            ProductId = product.ProductId,
            ProductName = product.ProductName,
            CategoryId = product.CategoryId,
            CategoryName = product.Category?.CategoryName ?? string.Empty,
            Price = product.Price,
            IsProductActive = product.IsActive,
            StockQuantity = 0,
            ReorderLevel = 0,
            IsLowStock = false,
            IsOutOfStock = true,
            LastUpdated = product.CreatedAt
        };
    }

    public async Task<InventoryResponseDto> UpdateInventoryAsync(
        int productId,
        UpdateInventoryDto dto)
    {
        if (productId <= 0)
        {
            throw new ArgumentException("Invalid product ID.");
        }

        ArgumentNullException.ThrowIfNull(dto);

        if (dto.StockQuantity < 0)
        {
            throw new ArgumentException("Stock quantity cannot be negative.");
        }

        if (dto.ReorderLevel < 0)
        {
            throw new ArgumentException("Reorder level cannot be negative.");
        }

        var product = await _productRepository.GetByIdAsync(productId);
        if (product == null)
        {
            throw new KeyNotFoundException("Product not found.");
        }

        var existing = await _inventoryRepository.GetByProductIdAsync(productId);
        if (existing == null)
        {
            var created = new Inventory
            {
                ProductId = productId,
                StockQuantity = dto.StockQuantity,
                ReorderLevel = dto.ReorderLevel,
                LastUpdated = DateTime.UtcNow,
                Product = product
            };

            await _inventoryRepository.CreateAsync(created);
            var reloaded = await _inventoryRepository.GetByProductIdAsync(productId);
            return MapToResponse(reloaded ?? created);
        }

        existing.StockQuantity = dto.StockQuantity;
        existing.ReorderLevel = dto.ReorderLevel;
        existing.LastUpdated = DateTime.UtcNow;

        await _inventoryRepository.UpdateAsync(existing);
        return MapToResponse(existing);
    }

    public async Task<InventoryResponseDto> AdjustStockAsync(
        int productId,
        AdjustStockDto dto)
    {
        if (productId <= 0)
        {
            throw new ArgumentException("Invalid product ID.");
        }

        ArgumentNullException.ThrowIfNull(dto);

        if (dto.QuantityChange == 0)
        {
            throw new ArgumentException("Quantity change cannot be zero.");
        }

        var product = await _productRepository.GetByIdAsync(productId);
        if (product == null)
        {
            throw new KeyNotFoundException("Product not found.");
        }

        var existing = await _inventoryRepository.GetByProductIdAsync(productId);
        var currentStock = existing?.StockQuantity ?? 0;
        var updatedStock = currentStock + dto.QuantityChange;

        if (updatedStock < 0)
        {
            throw new InvalidOperationException(
                $"Insufficient stock. Cannot reduce stock below zero (current: {currentStock}).");
        }

        if (existing == null)
        {
            var created = new Inventory
            {
                ProductId = productId,
                StockQuantity = updatedStock,
                ReorderLevel = 2,
                LastUpdated = DateTime.UtcNow,
                Product = product
            };

            await _inventoryRepository.CreateAsync(created);
            var reloaded = await _inventoryRepository.GetByProductIdAsync(productId);
            return MapToResponse(reloaded ?? created);
        }

        existing.StockQuantity = updatedStock;
        existing.LastUpdated = DateTime.UtcNow;

        await _inventoryRepository.UpdateAsync(existing);
        return MapToResponse(existing);
    }

    internal static InventoryResponseDto MapToResponse(Inventory inventory)
    {
        var stock = inventory.StockQuantity;
        var reorder = inventory.ReorderLevel;

        return new InventoryResponseDto
        {
            InventoryId = inventory.InventoryId,
            ProductId = inventory.ProductId,
            ProductName = inventory.Product?.ProductName ?? string.Empty,
            CategoryId = inventory.Product?.CategoryId ?? 0,
            CategoryName = inventory.Product?.Category?.CategoryName ?? string.Empty,
            Price = inventory.Product?.Price ?? 0m,
            IsProductActive = inventory.Product?.IsActive ?? false,
            StockQuantity = stock,
            ReorderLevel = reorder,
            IsLowStock = stock > 0 && stock <= reorder,
            IsOutOfStock = stock == 0,
            LastUpdated = inventory.LastUpdated
        };
    }
}

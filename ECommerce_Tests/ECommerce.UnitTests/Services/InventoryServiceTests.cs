using ECommerce.Api.DTOs.Inventory;
using ECommerce.Api.Models;
using ECommerce.Api.Repositories.Interfaces;
using ECommerce.Api.Services;
using Moq;

namespace ECommerce.UnitTests.Services;

public class InventoryServiceTests
{
    private readonly Mock<IInventoryRepository> _inventoryRepositoryMock;
    private readonly Mock<IProductRepository> _productRepositoryMock;
    private readonly InventoryService _inventoryService;

    public InventoryServiceTests()
    {
        _inventoryRepositoryMock = new Mock<IInventoryRepository>();
        _productRepositoryMock = new Mock<IProductRepository>();

        _inventoryService = new InventoryService(
            _inventoryRepositoryMock.Object,
            _productRepositoryMock.Object);
    }

    private static Product CreateProduct(int id = 1, string name = "Laptop")
    {
        return new Product
        {
            ProductId = id,
            ProductName = name,
            Price = 50000m,
            IsActive = true,
            CategoryId = 1,
            Category = new Category { CategoryId = 1, CategoryName = "Electronics", IsActive = true }
        };
    }

    [Fact]
    public async Task GetAllAsync_MapsLowStockAndOutOfStockFlagsCorrectly()
    {
        var inventories = new List<Inventory>
        {
            new() { InventoryId = 1, ProductId = 1, StockQuantity = 0, ReorderLevel = 2, Product = CreateProduct(1, "OutItem") },
            new() { InventoryId = 2, ProductId = 2, StockQuantity = 2, ReorderLevel = 3, Product = CreateProduct(2, "LowItem") },
            new() { InventoryId = 3, ProductId = 3, StockQuantity = 10, ReorderLevel = 3, Product = CreateProduct(3, "HealthyItem") }
        };

        _inventoryRepositoryMock.Setup(r => r.GetAllAsync(false)).ReturnsAsync(inventories);

        var result = await _inventoryService.GetAllAsync();

        Assert.Equal(3, result.Count);
        Assert.True(result[0].IsOutOfStock);
        Assert.False(result[0].IsLowStock);
        Assert.False(result[1].IsOutOfStock);
        Assert.True(result[1].IsLowStock);
        Assert.False(result[2].IsOutOfStock);
        Assert.False(result[2].IsLowStock);
    }

    [Fact]
    public async Task GetByProductIdAsync_WhenProductMissing_ThrowsKeyNotFoundException()
    {
        _inventoryRepositoryMock.Setup(r => r.GetByProductIdAsync(99)).ReturnsAsync((Inventory?)null);
        _productRepositoryMock.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((Product?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => _inventoryService.GetByProductIdAsync(99));
    }

    [Fact]
    public async Task UpdateInventoryAsync_WhenInventoryExists_UpdatesStockAndReorderLevel()
    {
        var product = CreateProduct(1, "Laptop");
        var inventory = new Inventory
        {
            InventoryId = 10,
            ProductId = 1,
            StockQuantity = 5,
            ReorderLevel = 2,
            Product = product
        };

        _productRepositoryMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(product);
        _inventoryRepositoryMock.Setup(r => r.GetByProductIdAsync(1)).ReturnsAsync(inventory);

        var result = await _inventoryService.UpdateInventoryAsync(1, new UpdateInventoryDto
        {
            StockQuantity = 25,
            ReorderLevel = 5
        });

        Assert.Equal(25, result.StockQuantity);
        Assert.Equal(5, result.ReorderLevel);
        Assert.False(result.IsLowStock);
        _inventoryRepositoryMock.Verify(r => r.UpdateAsync(inventory), Times.Once);
    }

    [Fact]
    public async Task UpdateInventoryAsync_WhenInventoryMissing_CreatesNewRecord()
    {
        var product = CreateProduct(1, "Laptop");
        Inventory? created = null;

        _productRepositoryMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(product);
        _inventoryRepositoryMock
            .SetupSequence(r => r.GetByProductIdAsync(1))
            .ReturnsAsync((Inventory?)null)
            .ReturnsAsync(() => created);
        _inventoryRepositoryMock
            .Setup(r => r.CreateAsync(It.IsAny<Inventory>()))
            .Callback<Inventory>(inv => { inv.InventoryId = 15; created = inv; })
            .ReturnsAsync(() => created!);

        var result = await _inventoryService.UpdateInventoryAsync(1, new UpdateInventoryDto
        {
            StockQuantity = 12,
            ReorderLevel = 3
        });

        Assert.Equal(15, result.InventoryId);
        Assert.Equal(12, result.StockQuantity);
        _inventoryRepositoryMock.Verify(r => r.CreateAsync(It.IsAny<Inventory>()), Times.Once);
    }

    [Fact]
    public async Task UpdateInventoryAsync_WithNegativeStock_ThrowsArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(
            () => _inventoryService.UpdateInventoryAsync(1, new UpdateInventoryDto
            {
                StockQuantity = -1,
                ReorderLevel = 2
            }));
    }

    [Fact]
    public async Task AdjustStockAsync_WithPositiveAndNegativeDelta_MaintainsStockConsistency()
    {
        var product = CreateProduct(1, "Mouse");
        var inventory = new Inventory
        {
            InventoryId = 2,
            ProductId = 1,
            StockQuantity = 10,
            ReorderLevel = 3,
            Product = product
        };

        _productRepositoryMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(product);
        _inventoryRepositoryMock.Setup(r => r.GetByProductIdAsync(1)).ReturnsAsync(inventory);

        var added = await _inventoryService.AdjustStockAsync(1, new AdjustStockDto { QuantityChange = 5 });
        Assert.Equal(15, added.StockQuantity);

        var reduced = await _inventoryService.AdjustStockAsync(1, new AdjustStockDto { QuantityChange = -12 });
        Assert.Equal(3, reduced.StockQuantity);
        Assert.True(reduced.IsLowStock);
    }

    [Fact]
    public async Task AdjustStockAsync_WhenReductionWouldGoNegative_ThrowsInvalidOperationException()
    {
        var product = CreateProduct(1, "Mouse");
        var inventory = new Inventory
        {
            InventoryId = 2,
            ProductId = 1,
            StockQuantity = 4,
            ReorderLevel = 2,
            Product = product
        };

        _productRepositoryMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(product);
        _inventoryRepositoryMock.Setup(r => r.GetByProductIdAsync(1)).ReturnsAsync(inventory);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _inventoryService.AdjustStockAsync(1, new AdjustStockDto { QuantityChange = -5 }));

        Assert.Contains("below zero", ex.Message);
        _inventoryRepositoryMock.Verify(r => r.UpdateAsync(It.IsAny<Inventory>()), Times.Never);
    }

    [Fact]
    public async Task AdjustStockAsync_WhenDeltaIsZero_ThrowsArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(
            () => _inventoryService.AdjustStockAsync(1, new AdjustStockDto { QuantityChange = 0 }));
    }
}

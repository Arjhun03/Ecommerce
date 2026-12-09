using ECommerce.Api.DTOs.Products;
using ECommerce.Api.Models;
using ECommerce.Api.Repositories.Interfaces;
using ECommerce.Api.Services;
using Moq;

namespace ECommerce.UnitTests.Services;

public class ProductCatalogServiceTests
{
    private readonly Mock<IProductRepository> _productRepositoryMock;
    private readonly Mock<ICategoryRepository> _categoryRepositoryMock;
    private readonly ProductService _productService;

    public ProductCatalogServiceTests()
    {
        _productRepositoryMock = new Mock<IProductRepository>();
        _categoryRepositoryMock = new Mock<ICategoryRepository>();

        _productService = new ProductService(
            _productRepositoryMock.Object,
            _categoryRepositoryMock.Object);
    }

    private static Product CreateProduct(
        int id,
        string name,
        decimal price,
        int stockQuantity = 10)
    {
        return new Product
        {
            ProductId = id,
            ProductName = name,
            Description = $"{name} description",
            Price = price,
            CategoryId = 1,
            Category = new Category
            {
                CategoryId = 1,
                CategoryName = "Electronics",
                IsActive = true
            },
            IsActive = true,
            Inventory = new Inventory
            {
                InventoryId = id,
                ProductId = id,
                StockQuantity = stockQuantity,
                ReorderLevel = 2
            }
        };
    }

    [Fact]
    public async Task GetPagedAsync_ReturnsPagedResultWithStockAndTotals()
    {
        // Arrange
        var products = new List<Product>
        {
            CreateProduct(1, "iPhone 16", 79999m, 5),
            CreateProduct(2, "Galaxy Phone", 64999m, 0)
        };

        _productRepositoryMock
            .Setup(r => r.GetPagedAsync(It.IsAny<ProductQueryDto>()))
            .ReturnsAsync((products, 12));

        var query = new ProductQueryDto
        {
            Search = "  phone  ",
            CategoryId = 1,
            MinPrice = 50000m,
            MaxPrice = 90000m,
            PageNumber = 2,
            PageSize = 5,
            SortBy = "PRICE",
            SortOrder = "DESC"
        };

        // Act
        var result = await _productService.GetPagedAsync(query);

        // Assert
        Assert.Equal(2, result.Items.Count);
        Assert.Equal(2, result.PageNumber);
        Assert.Equal(5, result.PageSize);
        Assert.Equal(12, result.TotalRecords);
        Assert.Equal(3, result.TotalPages);
        Assert.Equal(5, result.Items[0].StockQuantity);
        Assert.True(result.Items[0].IsInStock);
        Assert.Equal(0, result.Items[1].StockQuantity);
        Assert.False(result.Items[1].IsInStock);

        _productRepositoryMock.Verify(
            r => r.GetPagedAsync(It.Is<ProductQueryDto>(q =>
                q.Search == "phone" &&
                q.CategoryId == 1 &&
                q.MinPrice == 50000m &&
                q.MaxPrice == 90000m &&
                q.PageNumber == 2 &&
                q.PageSize == 5 &&
                q.SortBy == "price" &&
                q.SortOrder == "desc" &&
                q.ActiveOnly == true)),
            Times.Once);
    }

    [Fact]
    public async Task GetPagedAsync_WhenNoRecordsMatch_ReturnsZeroTotalPages()
    {
        // Arrange
        _productRepositoryMock
            .Setup(r => r.GetPagedAsync(It.IsAny<ProductQueryDto>()))
            .ReturnsAsync((new List<Product>(), 0));

        // Act
        var result = await _productService.GetPagedAsync(new ProductQueryDto());

        // Assert
        Assert.Empty(result.Items);
        Assert.Equal(1, result.PageNumber);
        Assert.Equal(10, result.PageSize);
        Assert.Equal(0, result.TotalRecords);
        Assert.Equal(0, result.TotalPages);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task GetPagedAsync_WithInvalidCategoryId_ThrowsArgumentException(int categoryId)
    {
        var query = new ProductQueryDto { CategoryId = categoryId };

        await Assert.ThrowsAsync<ArgumentException>(
            () => _productService.GetPagedAsync(query));
    }

    [Fact]
    public async Task GetPagedAsync_WithNegativeMinPrice_ThrowsArgumentException()
    {
        var query = new ProductQueryDto { MinPrice = -1m };

        await Assert.ThrowsAsync<ArgumentException>(
            () => _productService.GetPagedAsync(query));
    }

    [Fact]
    public async Task GetPagedAsync_WithNegativeMaxPrice_ThrowsArgumentException()
    {
        var query = new ProductQueryDto { MaxPrice = -10m };

        await Assert.ThrowsAsync<ArgumentException>(
            () => _productService.GetPagedAsync(query));
    }

    [Fact]
    public async Task GetPagedAsync_WhenMinPriceExceedsMaxPrice_ThrowsArgumentException()
    {
        var query = new ProductQueryDto { MinPrice = 500m, MaxPrice = 100m };

        await Assert.ThrowsAsync<ArgumentException>(
            () => _productService.GetPagedAsync(query));
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(-1, 10)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public async Task GetPagedAsync_WithInvalidPagination_ThrowsArgumentException(
        int pageNumber,
        int pageSize)
    {
        var query = new ProductQueryDto
        {
            PageNumber = pageNumber,
            PageSize = pageSize
        };

        await Assert.ThrowsAsync<ArgumentException>(
            () => _productService.GetPagedAsync(query));
    }

    [Fact]
    public async Task GetPagedAsync_WithInvalidSortBy_ThrowsArgumentException()
    {
        var query = new ProductQueryDto { SortBy = "rating" };

        await Assert.ThrowsAsync<ArgumentException>(
            () => _productService.GetPagedAsync(query));
    }

    [Fact]
    public async Task GetPagedAsync_WithInvalidSortOrder_ThrowsArgumentException()
    {
        var query = new ProductQueryDto { SortOrder = "random" };

        await Assert.ThrowsAsync<ArgumentException>(
            () => _productService.GetPagedAsync(query));
    }
}

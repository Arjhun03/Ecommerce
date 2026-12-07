
using ECommerce.Api.DTOs.Products;
using ECommerce.Api.Models;
using ECommerce.Api.Repositories.Interfaces;
using ECommerce.Api.Services;
using Moq;

namespace ECommerce.UnitTests.Services;

public class ProductServiceTests
{
    private readonly Mock<IProductRepository> _productRepositoryMock;
    private readonly Mock<ICategoryRepository> _categoryRepositoryMock;
    private readonly ProductService _productService;

    public ProductServiceTests()
    {
        _productRepositoryMock = new Mock<IProductRepository>();
        _categoryRepositoryMock = new Mock<ICategoryRepository>();

        _productService = new ProductService(
            _productRepositoryMock.Object,
            _categoryRepositoryMock.Object);
    }

    private static Category CreateCategory()
    {
        return new Category
        {
            CategoryId = 1,
            CategoryName = "Electronics",
            IsActive = true
        };
    }

    private static Product CreateProduct()
    {
        var category = CreateCategory();

        return new Product
        {
            ProductId = 1,
            ProductName = "Laptop",
            Description = "Test laptop",
            Price = 50000,
            ImageUrl = "https://example.com/laptop.jpg",
            CategoryId = category.CategoryId,
            Category = category,
            IsActive = true
        };
    }

    [Fact]
    public async Task GetAllAsync_ReturnsProducts()
    {
        // Arrange
        var products = new List<Product>
        {
            CreateProduct()
        };

        _productRepositoryMock
            .Setup(r => r.GetAllAsync(null))
            .ReturnsAsync(products);

        // Act
        var result = await _productService.GetAllAsync();

        // Assert
        Assert.Single(result);
        Assert.Equal("Laptop", result[0].ProductName);
        Assert.Equal("Electronics", result[0].CategoryName);
    }

    [Fact]
    public async Task GetAllAsync_WithCategoryId_FiltersProducts()
    {
        // Arrange
        var products = new List<Product>
        {
            CreateProduct()
        };

        _productRepositoryMock
            .Setup(r => r.GetAllAsync(1))
            .ReturnsAsync(products);

        // Act
        var result = await _productService.GetAllAsync(1);

        // Assert
        Assert.Single(result);

        _productRepositoryMock.Verify(
            r => r.GetAllAsync(1),
            Times.Once);
    }

    [Fact]
    public async Task GetByIdAsync_WhenProductExists_ReturnsProduct()
    {
        // Arrange
        var product = CreateProduct();

        _productRepositoryMock
            .Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(product);

        // Act
        var result = await _productService.GetByIdAsync(1);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Laptop", result.ProductName);
        Assert.Equal(50000, result.Price);
    }

    [Fact]
    public async Task GetByIdAsync_WhenProductDoesNotExist_ReturnsNull()
    {
        // Arrange
        _productRepositoryMock
            .Setup(r => r.GetByIdAsync(99))
            .ReturnsAsync((Product?)null);

        // Act
        var result = await _productService.GetByIdAsync(99);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task CreateAsync_WithValidCategory_CreatesProduct()
    {
        // Arrange
        var category = CreateCategory();
        Product? savedProduct = null;

        _categoryRepositoryMock
            .Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(category);

        _productRepositoryMock
            .Setup(r => r.AddAsync(It.IsAny<Product>()))
            .Callback<Product>(product =>
            {
                product.ProductId = 1;
                product.Category = category;
                savedProduct = product;
            })
            .Returns(Task.CompletedTask);

        _productRepositoryMock
            .Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(() => savedProduct);

        var dto = new CreateProductDto
        {
            ProductName = "  Laptop  ",
            Description = "  Test laptop  ",
            Price = 50000,
            ImageUrl = "https://example.com/laptop.jpg",
            CategoryId = 1,
            IsActive = true
        };

        // Act
        var result = await _productService.CreateAsync(dto);

        // Assert
        Assert.Equal("Laptop", result.ProductName);
        Assert.Equal("Test laptop", result.Description);
        Assert.Equal("Electronics", result.CategoryName);

        _productRepositoryMock.Verify(
            r => r.AddAsync(It.IsAny<Product>()),
            Times.Once);
    }

    [Fact]
    public async Task CreateAsync_WhenCategoryDoesNotExist_ThrowsException()
    {
        // Arrange
        _categoryRepositoryMock
            .Setup(r => r.GetByIdAsync(99))
            .ReturnsAsync((Category?)null);

        var dto = new CreateProductDto
        {
            ProductName = "Laptop",
            Price = 50000,
            CategoryId = 99
        };

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _productService.CreateAsync(dto));

        // Assert
        Assert.Equal(
            "Selected category does not exist.",
            exception.Message);

        _productRepositoryMock.Verify(
            r => r.AddAsync(It.IsAny<Product>()),
            Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_WhenProductDoesNotExist_ReturnsNull()
    {
        // Arrange
        _productRepositoryMock
            .Setup(r => r.GetByIdAsync(99))
            .ReturnsAsync((Product?)null);

        var dto = new UpdateProductDto
        {
            ProductName = "Updated Laptop",
            Price = 60000,
            CategoryId = 1,
            IsActive = true
        };

        // Act
        var result = await _productService.UpdateAsync(99, dto);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task UpdateAsync_WhenCategoryDoesNotExist_ThrowsException()
    {
        // Arrange
        var product = CreateProduct();

        _productRepositoryMock
            .Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(product);

        _categoryRepositoryMock
            .Setup(r => r.GetByIdAsync(99))
            .ReturnsAsync((Category?)null);

        var dto = new UpdateProductDto
        {
            ProductName = "Updated Laptop",
            Price = 60000,
            CategoryId = 99,
            IsActive = true
        };

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _productService.UpdateAsync(1, dto));

        // Assert
        Assert.Equal(
            "Selected category does not exist.",
            exception.Message);

        _productRepositoryMock.Verify(
            r => r.UpdateAsync(It.IsAny<Product>()),
            Times.Never);
    }

    [Fact]
    public async Task DeleteAsync_WhenProductExists_ReturnsTrue()
    {
        // Arrange
        var product = CreateProduct();

        _productRepositoryMock
            .Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(product);

        _productRepositoryMock
            .Setup(r => r.DeleteAsync(product))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _productService.DeleteAsync(1);

        // Assert
        Assert.True(result);

        _productRepositoryMock.Verify(
            r => r.DeleteAsync(product),
            Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_WhenProductDoesNotExist_ReturnsFalse()
    {
        // Arrange
        _productRepositoryMock
            .Setup(r => r.GetByIdAsync(99))
            .ReturnsAsync((Product?)null);

        // Act
        var result = await _productService.DeleteAsync(99);

        // Assert
        Assert.False(result);

        _productRepositoryMock.Verify(
            r => r.DeleteAsync(It.IsAny<Product>()),
            Times.Never);
    }
}

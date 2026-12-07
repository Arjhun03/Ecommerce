
using ECommerce.Api.DTOs.Categories;
using ECommerce.Api.Models;
using ECommerce.Api.Repositories.Interfaces;
using ECommerce.Api.Services;
using Moq;

namespace ECommerce.UnitTests.Services;

public class CategoryServiceTests
{
    private readonly Mock<ICategoryRepository> _repositoryMock;
    private readonly CategoryService _service;

    public CategoryServiceTests()
    {
        _repositoryMock = new Mock<ICategoryRepository>();
        _service = new CategoryService(_repositoryMock.Object);
    }

    [Fact]
    public async Task GetAllAsync_ShouldReturnAllCategories()
    {
        // Arrange
        var categories = new List<Category>
        {
            new()
            {
                CategoryId = 1,
                CategoryName = "Electronics",
                Description = "Electronic products",
                IsActive = true
            },
            new()
            {
                CategoryId = 2,
                CategoryName = "Clothing",
                Description = "Clothing products",
                IsActive = true
            }
        };

        _repositoryMock
            .Setup(r => r.GetAllAsync())
            .ReturnsAsync(categories);

        // Act
        var result = await _service.GetAllAsync();

        // Assert
        Assert.Equal(2, result.Count);
        Assert.Equal("Electronics", result[0].CategoryName);
        Assert.Equal("Clothing", result[1].CategoryName);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnCategory_WhenCategoryExists()
    {
        // Arrange
        var category = new Category
        {
            CategoryId = 1,
            CategoryName = "Electronics",
            Description = "Electronic products",
            IsActive = true
        };

        _repositoryMock
            .Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(category);

        // Act
        var result = await _service.GetByIdAsync(1);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(1, result.CategoryId);
        Assert.Equal("Electronics", result.CategoryName);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnNull_WhenCategoryDoesNotExist()
    {
        // Arrange
        _repositoryMock
            .Setup(r => r.GetByIdAsync(100))
            .ReturnsAsync((Category?)null);

        // Act
        var result = await _service.GetByIdAsync(100);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task CreateAsync_ShouldCreateCategory_WhenNameIsUnique()
    {
        // Arrange
        var dto = new CreateCategoryDto
        {
            CategoryName = " Electronics ",
            Description = "Electronic products",
            IsActive = true
        };

        _repositoryMock
            .Setup(r => r.CategoryExistsAsync("Electronics"))
            .ReturnsAsync(false);

        _repositoryMock
            .Setup(r => r.AddAsync(It.IsAny<Category>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _service.CreateAsync(dto);

        // Assert
        Assert.Equal("Electronics", result.CategoryName);

        _repositoryMock.Verify(
            r => r.AddAsync(It.Is<Category>(c =>
                c.CategoryName == "Electronics" &&
                c.IsActive)),
            Times.Once);
    }

    [Fact]
    public async Task CreateAsync_ShouldThrowException_WhenCategoryAlreadyExists()
    {
        // Arrange
        var dto = new CreateCategoryDto
        {
            CategoryName = "Electronics",
            Description = "Electronic products",
            IsActive = true
        };

        _repositoryMock
            .Setup(r => r.CategoryExistsAsync("Electronics"))
            .ReturnsAsync(true);

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.CreateAsync(dto));

        // Assert
        Assert.Equal(
            "A category with this name already exists.",
            exception.Message);

        _repositoryMock.Verify(
            r => r.AddAsync(It.IsAny<Category>()),
            Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_ShouldReturnNull_WhenCategoryDoesNotExist()
    {
        // Arrange
        var dto = new UpdateCategoryDto
        {
            CategoryName = "Updated Electronics",
            Description = "Updated description",
            IsActive = true
        };

        _repositoryMock
            .Setup(r => r.GetByIdAsync(100))
            .ReturnsAsync((Category?)null);

        // Act
        var result = await _service.UpdateAsync(100, dto);

        // Assert
        Assert.Null(result);

        _repositoryMock.Verify(
            r => r.UpdateAsync(It.IsAny<Category>()),
            Times.Never);
    }

    [Fact]
    public async Task DeleteAsync_ShouldReturnFalse_WhenCategoryDoesNotExist()
    {
        // Arrange
        _repositoryMock
            .Setup(r => r.GetByIdAsync(100))
            .ReturnsAsync((Category?)null);

        // Act
        var result = await _service.DeleteAsync(100);

        // Assert
        Assert.False(result);

        _repositoryMock.Verify(
            r => r.DeleteAsync(It.IsAny<Category>()),
            Times.Never);
    }
}

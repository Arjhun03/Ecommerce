using ECommerce.Api.Controllers;
using ECommerce.Api.DTOs.Common;
using ECommerce.Api.DTOs.Products;
using ECommerce.Api.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace ECommerce.UnitTests.Controllers;

public class ProductsControllerTests
{
    private readonly Mock<IProductService> _productServiceMock;
    private readonly ProductsController _controller;

    public ProductsControllerTests()
    {
        _productServiceMock = new Mock<IProductService>();
        _controller = new ProductsController(_productServiceMock.Object);
    }

    [Fact]
    public async Task GetAll_WithoutCatalogParams_ReturnsProductList()
    {
        var products = new List<ProductResponseDto>
        {
            new() { ProductId = 1, ProductName = "Laptop", Price = 50000m }
        };

        _productServiceMock.Setup(s => s.GetAllAsync(null)).ReturnsAsync(products);

        var result = await _controller.GetAll(new ProductQueryDto());

        var okResult = Assert.IsType<OkObjectResult>(result);
        var returned = Assert.IsType<List<ProductResponseDto>>(okResult.Value);
        Assert.Single(returned);
    }

    [Fact]
    public async Task GetAll_WithSearchAndPaginationParams_ReturnsPagedResult()
    {
        var paged = new PagedResultDto<ProductResponseDto>
        {
            Items = new List<ProductResponseDto>
            {
                new() { ProductId = 1, ProductName = "Phone", Price = 20000m, StockQuantity = 5 }
            },
            PageNumber = 1,
            PageSize = 10,
            TotalRecords = 1,
            TotalPages = 1
        };

        _productServiceMock
            .Setup(s => s.GetPagedAsync(It.IsAny<ProductQueryDto>()))
            .ReturnsAsync(paged);

        var result = await _controller.GetAll(new ProductQueryDto
        {
            Search = "phone",
            PageNumber = 1,
            PageSize = 10
        });

        var okResult = Assert.IsType<OkObjectResult>(result);
        var returned = Assert.IsType<PagedResultDto<ProductResponseDto>>(okResult.Value);
        Assert.Single(returned.Items);
        Assert.Equal(1, returned.TotalRecords);
    }

    [Fact]
    public async Task GetAll_WithInvalidCatalogParams_ReturnsBadRequest()
    {
        _productServiceMock
            .Setup(s => s.GetPagedAsync(It.IsAny<ProductQueryDto>()))
            .ThrowsAsync(new ArgumentException("Minimum price cannot be greater than maximum price."));

        var result = await _controller.GetAll(new ProductQueryDto
        {
            MinPrice = 500m,
            MaxPrice = 100m
        });

        Assert.IsType<BadRequestObjectResult>(result);
    }
}

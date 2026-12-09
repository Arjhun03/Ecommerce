using ECommerce.Api.Data;
using ECommerce.Api.DTOs.Products;
using ECommerce.Api.Models;
using ECommerce.Api.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.UnitTests.Repositories;

public class ProductRepositoryTests
{
    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var context = new ApplicationDbContext(options);

        var electronics = new Category
        {
            CategoryId = 1,
            CategoryName = "Electronics",
            IsActive = true
        };
        var accessories = new Category
        {
            CategoryId = 2,
            CategoryName = "Accessories",
            IsActive = true
        };
        var archived = new Category
        {
            CategoryId = 3,
            CategoryName = "Archived",
            IsActive = false
        };

        context.Categories.AddRange(electronics, accessories, archived);

        context.Products.AddRange(
            new Product
            {
                ProductId = 1,
                ProductName = "Alpha Phone",
                Price = 500m,
                CategoryId = 1,
                IsActive = true,
                Inventory = new Inventory { ProductId = 1, StockQuantity = 5, ReorderLevel = 1 }
            },
            new Product
            {
                ProductId = 2,
                ProductName = "Zeta Phone Pro",
                Price = 1200m,
                CategoryId = 1,
                IsActive = true,
                Inventory = new Inventory { ProductId = 2, StockQuantity = 3, ReorderLevel = 1 }
            },
            new Product
            {
                ProductId = 3,
                ProductName = "Beta Phone Case",
                Price = 150m,
                CategoryId = 2,
                IsActive = true,
                Inventory = new Inventory { ProductId = 3, StockQuantity = 20, ReorderLevel = 2 }
            },
            new Product
            {
                ProductId = 4,
                ProductName = "Inactive Phone",
                Price = 300m,
                CategoryId = 1,
                IsActive = false,
                Inventory = new Inventory { ProductId = 4, StockQuantity = 10, ReorderLevel = 1 }
            },
            new Product
            {
                ProductId = 5,
                ProductName = "Archived Category Phone",
                Price = 400m,
                CategoryId = 3,
                IsActive = true,
                Inventory = new Inventory { ProductId = 5, StockQuantity = 10, ReorderLevel = 1 }
            }
        );

        context.SaveChanges();
        return context;
    }

    [Fact]
    public async Task GetPagedAsync_FiltersActiveProductsBySearchCategoryAndPrice()
    {
        using var context = CreateContext();
        var repository = new ProductRepository(context);

        var (items, total) = await repository.GetPagedAsync(new ProductQueryDto
        {
            Search = "phone",
            CategoryId = 1,
            MinPrice = 400m,
            MaxPrice = 1000m,
            ActiveOnly = true,
            PageNumber = 1,
            PageSize = 10
        });

        Assert.Equal(1, total);
        Assert.Single(items);
        Assert.Equal("Alpha Phone", items[0].ProductName);
    }

    [Fact]
    public async Task GetPagedAsync_SortsByPriceDescending()
    {
        using var context = CreateContext();
        var repository = new ProductRepository(context);

        var (items, total) = await repository.GetPagedAsync(new ProductQueryDto
        {
            SortBy = "price",
            SortOrder = "desc",
            ActiveOnly = true,
            PageNumber = 1,
            PageSize = 10
        });

        Assert.Equal(3, total);
        Assert.Equal(new[] { 1200m, 500m, 150m }, items.Select(p => p.Price).ToArray());
    }

    [Fact]
    public async Task GetPagedAsync_SortsByNameAscendingAndPaginates()
    {
        using var context = CreateContext();
        var repository = new ProductRepository(context);

        var (page1, total1) = await repository.GetPagedAsync(new ProductQueryDto
        {
            SortBy = "name",
            SortOrder = "asc",
            ActiveOnly = true,
            PageNumber = 1,
            PageSize = 2
        });

        var (page2, total2) = await repository.GetPagedAsync(new ProductQueryDto
        {
            SortBy = "name",
            SortOrder = "asc",
            ActiveOnly = true,
            PageNumber = 2,
            PageSize = 2
        });

        Assert.Equal(3, total1);
        Assert.Equal(3, total2);
        Assert.Equal(new[] { "Alpha Phone", "Beta Phone Case" }, page1.Select(p => p.ProductName).ToArray());
        Assert.Equal(new[] { "Zeta Phone Pro" }, page2.Select(p => p.ProductName).ToArray());
    }
}

using ECommerce.Api.DTOs.Common;
using ECommerce.Api.DTOs.Products;
using ECommerce.Api.Models;
using ECommerce.Api.Repositories.Interfaces;
using ECommerce.Api.Services.Interfaces;

namespace ECommerce.Api.Services;

public class ProductService : IProductService
{
    private const int DefaultPageNumber = 1;
    private const int DefaultPageSize = 10;
    private const int MaxPageSize = 100;

    private readonly IProductRepository _productRepository;
    private readonly ICategoryRepository _categoryRepository;

    public ProductService(
        IProductRepository productRepository,
        ICategoryRepository categoryRepository)
    {
        _productRepository = productRepository;
        _categoryRepository = categoryRepository;
    }

    public async Task<List<ProductResponseDto>> GetAllAsync(
        int? categoryId = null)
    {
        var products = await _productRepository.GetAllAsync(categoryId);

        return products.Select(MapToResponse).ToList();
    }

    public async Task<PagedResultDto<ProductResponseDto>> GetPagedAsync(
        ProductQueryDto query)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (query.CategoryId.HasValue && query.CategoryId.Value <= 0)
        {
            throw new ArgumentException("Category ID must be greater than zero.");
        }

        if (query.MinPrice.HasValue && query.MinPrice.Value < 0)
        {
            throw new ArgumentException("Minimum price cannot be negative.");
        }

        if (query.MaxPrice.HasValue && query.MaxPrice.Value < 0)
        {
            throw new ArgumentException("Maximum price cannot be negative.");
        }

        if (query.MinPrice.HasValue &&
            query.MaxPrice.HasValue &&
            query.MinPrice.Value > query.MaxPrice.Value)
        {
            throw new ArgumentException("Minimum price cannot be greater than maximum price.");
        }

        var pageNumber = query.PageNumber ?? DefaultPageNumber;
        var pageSize = query.PageSize ?? DefaultPageSize;

        if (pageNumber < 1)
        {
            throw new ArgumentException("Page number must be at least 1.");
        }

        if (pageSize < 1 || pageSize > MaxPageSize)
        {
            throw new ArgumentException($"Page size must be between 1 and {MaxPageSize}.");
        }

        var normalizedSortBy = query.SortBy?.Trim().ToLowerInvariant();
        if (!string.IsNullOrEmpty(normalizedSortBy) &&
            normalizedSortBy is not ("name" or "productname" or "price"))
        {
            throw new ArgumentException("Invalid sort field. Allowed values are 'name' and 'price'.");
        }

        var normalizedSortOrder = query.SortOrder?.Trim().ToLowerInvariant();
        if (!string.IsNullOrEmpty(normalizedSortOrder) &&
            normalizedSortOrder is not ("asc" or "desc"))
        {
            throw new ArgumentException("Invalid sort order. Allowed values are 'asc' and 'desc'.");
        }

        var normalizedQuery = new ProductQueryDto
        {
            Search = string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(),
            CategoryId = query.CategoryId,
            MinPrice = query.MinPrice,
            MaxPrice = query.MaxPrice,
            PageNumber = pageNumber,
            PageSize = pageSize,
            SortBy = normalizedSortBy,
            SortOrder = string.IsNullOrEmpty(normalizedSortOrder) ? "asc" : normalizedSortOrder,
            ActiveOnly = query.ActiveOnly ?? true
        };

        var (items, totalRecords) = await _productRepository.GetPagedAsync(normalizedQuery);
        var totalPages = totalRecords == 0
            ? 0
            : (int)Math.Ceiling(totalRecords / (double)pageSize);

        return new PagedResultDto<ProductResponseDto>
        {
            Items = items.Select(MapToResponse).ToList(),
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalRecords = totalRecords,
            TotalPages = totalPages
        };
    }

    public async Task<ProductResponseDto?> GetByIdAsync(int id)
    {
        var product = await _productRepository.GetByIdAsync(id);

        return product == null ? null : MapToResponse(product);
    }

    public async Task<ProductResponseDto> CreateAsync(CreateProductDto dto)
    {
        var category = await _categoryRepository.GetByIdAsync(dto.CategoryId);

        if (category == null)
        {
            throw new InvalidOperationException("Selected category does not exist.");
        }

        var product = new Product
        {
            ProductName = dto.ProductName.Trim(),
            Description = dto.Description?.Trim(),
            Price = dto.Price,
            ImageUrl = dto.ImageUrl,
            CategoryId = dto.CategoryId,
            IsActive = dto.IsActive,
            Inventory = new Inventory
            {
                StockQuantity = dto.StockQuantity ?? 10,
                ReorderLevel = 2,
                LastUpdated = DateTime.UtcNow
            }
        };

        await _productRepository.AddAsync(product);

        // Reload the product with its Category navigation property.
        var savedProduct = await _productRepository.GetByIdAsync(product.ProductId);

        return MapToResponse(savedProduct!);
    }

    public async Task<ProductResponseDto?> UpdateAsync(
        int id,
        UpdateProductDto dto)
    {
        var product = await _productRepository.GetByIdAsync(id);

        if (product == null)
        {
            return null;
        }

        var category = await _categoryRepository.GetByIdAsync(dto.CategoryId);

        if (category == null)
        {
            throw new InvalidOperationException("Selected category does not exist.");
        }

        product.ProductName = dto.ProductName.Trim();
        product.Description = dto.Description?.Trim();
        product.Price = dto.Price;
        product.ImageUrl = dto.ImageUrl;
        product.CategoryId = dto.CategoryId;
        product.IsActive = dto.IsActive;

        if (dto.StockQuantity.HasValue)
        {
            if (product.Inventory == null)
            {
                product.Inventory = new Inventory
                {
                    ProductId = product.ProductId,
                    StockQuantity = dto.StockQuantity.Value,
                    ReorderLevel = 2,
                    LastUpdated = DateTime.UtcNow
                };
            }
            else
            {
                product.Inventory.StockQuantity = dto.StockQuantity.Value;
                product.Inventory.LastUpdated = DateTime.UtcNow;
            }
        }

        await _productRepository.UpdateAsync(product);

        var updatedProduct = await _productRepository.GetByIdAsync(id);

        return MapToResponse(updatedProduct!);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var product = await _productRepository.GetByIdAsync(id);

        if (product == null)
        {
            return false;
        }

        await _productRepository.DeleteAsync(product);

        return true;
    }

    private static ProductResponseDto MapToResponse(Product product)
    {
        return new ProductResponseDto
        {
            ProductId = product.ProductId,
            ProductName = product.ProductName,
            Description = product.Description,
            Price = product.Price,
            ImageUrl = product.ImageUrl,
            CategoryId = product.CategoryId,
            CategoryName = product.Category.CategoryName,
            IsActive = product.IsActive,
            StockQuantity = product.Inventory?.StockQuantity ?? 0
        };
    }
}
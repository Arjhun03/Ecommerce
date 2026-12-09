using ECommerce.Api.DTOs.Common;
using ECommerce.Api.DTOs.Products;

namespace ECommerce.Api.Services.Interfaces;

public interface IProductService
{
    Task<List<ProductResponseDto>> GetAllAsync(int? categoryId = null);

    Task<PagedResultDto<ProductResponseDto>> GetPagedAsync(ProductQueryDto query);

    Task<ProductResponseDto?> GetByIdAsync(int id);

    Task<ProductResponseDto> CreateAsync(CreateProductDto dto);

    Task<ProductResponseDto?> UpdateAsync(int id, UpdateProductDto dto);

    Task<bool> DeleteAsync(int id);
}
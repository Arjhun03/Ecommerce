using ECommerce.Api.DTOs.Products;
using ECommerce.Api.Models;

namespace ECommerce.Api.Repositories.Interfaces;

public interface IProductRepository
{
    Task<List<Product>> GetAllAsync(int? categoryId = null);

    Task<(List<Product> Items, int TotalRecords)> GetPagedAsync(ProductQueryDto query);

    Task<Product?> GetByIdAsync(int id);

    Task AddAsync(Product product);

    Task UpdateAsync(Product product);

    Task DeleteAsync(Product product);
}
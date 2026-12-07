using ECommerce.Api.Models;

namespace ECommerce.Api.Repositories.Interfaces;

public interface ICategoryRepository
{
    Task<List<Category>> GetAllAsync();

    Task<Category?> GetByIdAsync(int id);

    Task<bool> CategoryExistsAsync(string categoryName);

    Task<bool> CategoryExistsAsync(string categoryName, int excludeId);

    Task<bool> HasProductsAsync(int categoryId);

    Task AddAsync(Category category);

    Task UpdateAsync(Category category);

    Task DeleteAsync(Category category);
}
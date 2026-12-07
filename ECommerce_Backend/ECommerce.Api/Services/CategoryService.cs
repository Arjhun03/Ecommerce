using ECommerce.Api.DTOs.Categories;
using ECommerce.Api.Models;
using ECommerce.Api.Repositories.Interfaces;
using ECommerce.Api.Services.Interfaces;

namespace ECommerce.Api.Services;

public class CategoryService : ICategoryService
{
    private readonly ICategoryRepository _repository;

    public CategoryService(ICategoryRepository repository)
    {
        _repository = repository;
    }

    public async Task<List<CategoryResponseDto>> GetAllAsync()
    {
        var categories = await _repository.GetAllAsync();

        return categories.Select(MapToResponse).ToList();
    }

    public async Task<CategoryResponseDto?> GetByIdAsync(int id)
    {
        var category = await _repository.GetByIdAsync(id);

        return category == null ? null : MapToResponse(category);
    }

    public async Task<CategoryResponseDto> CreateAsync(
        CreateCategoryDto dto)
    {
        var categoryName = dto.CategoryName.Trim();

        if (await _repository.CategoryExistsAsync(categoryName))
        {
            throw new InvalidOperationException(
                "A category with this name already exists.");
        }

        var category = new Category
        {
            CategoryName = categoryName,
            Description = dto.Description?.Trim(),
            IsActive = dto.IsActive
        };

        await _repository.AddAsync(category);

        return MapToResponse(category);
    }

    public async Task<CategoryResponseDto?> UpdateAsync(
        int id,
        UpdateCategoryDto dto)
    {
        var category = await _repository.GetByIdAsync(id);

        if (category == null)
        {
            return null;
        }

        var categoryName = dto.CategoryName.Trim();

        if (await _repository.CategoryExistsAsync(categoryName, id))
        {
            throw new InvalidOperationException(
                "Another category with this name already exists.");
        }

        category.CategoryName = categoryName;
        category.Description = dto.Description?.Trim();
        category.IsActive = dto.IsActive;

        await _repository.UpdateAsync(category);

        return MapToResponse(category);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var category = await _repository.GetByIdAsync(id);

        if (category == null)
        {
            return false;
        }

        if (await _repository.HasProductsAsync(id))
        {
            throw new InvalidOperationException(
                "Cannot delete this category because products are associated with it.");
        }

        await _repository.DeleteAsync(category);

        return true;
    }

    private static CategoryResponseDto MapToResponse(Category category)
    {
        return new CategoryResponseDto
        {
            CategoryId = category.CategoryId,
            CategoryName = category.CategoryName,
            Description = category.Description,
            IsActive = category.IsActive,
            ProductCount = category.Products.Count
        };
    }
}
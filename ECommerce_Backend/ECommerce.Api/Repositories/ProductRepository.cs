using ECommerce.Api.Data;
using ECommerce.Api.DTOs.Products;
using ECommerce.Api.Models;
using ECommerce.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Api.Repositories;

public class ProductRepository : IProductRepository
{
    private readonly ApplicationDbContext _context;

    public ProductRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<Product>> GetAllAsync(int? categoryId = null)
    {
        IQueryable<Product> query = _context.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Inventory);

        if (categoryId.HasValue)
        {
            query = query.Where(p => p.CategoryId == categoryId.Value);
        }

        return await query
            .OrderBy(p => p.ProductId)
            .ToListAsync();
    }

    public async Task<(List<Product> Items, int TotalRecords)> GetPagedAsync(
        ProductQueryDto query)
    {
        IQueryable<Product> productQuery = _context.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Inventory);

        var activeOnly = query.ActiveOnly ?? true;
        if (activeOnly)
        {
            productQuery = productQuery.Where(p => p.IsActive && p.Category.IsActive);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            productQuery = productQuery.Where(p =>
                p.ProductName.ToLower().Contains(term));
        }

        if (query.CategoryId.HasValue)
        {
            productQuery = productQuery.Where(p =>
                p.CategoryId == query.CategoryId.Value);
        }

        if (query.MinPrice.HasValue)
        {
            productQuery = productQuery.Where(p =>
                p.Price >= query.MinPrice.Value);
        }

        if (query.MaxPrice.HasValue)
        {
            productQuery = productQuery.Where(p =>
                p.Price <= query.MaxPrice.Value);
        }

        var sortBy = query.SortBy?.Trim().ToLowerInvariant();
        var isDescending = string.Equals(
            query.SortOrder?.Trim(),
            "desc",
            StringComparison.OrdinalIgnoreCase);

        productQuery = sortBy switch
        {
            "name" or "productname" => isDescending
                ? productQuery.OrderByDescending(p => p.ProductName).ThenByDescending(p => p.ProductId)
                : productQuery.OrderBy(p => p.ProductName).ThenBy(p => p.ProductId),
            "price" => isDescending
                ? productQuery.OrderByDescending(p => p.Price).ThenByDescending(p => p.ProductId)
                : productQuery.OrderBy(p => p.Price).ThenBy(p => p.ProductId),
            _ => isDescending
                ? productQuery.OrderByDescending(p => p.ProductId)
                : productQuery.OrderBy(p => p.ProductId)
        };

        var totalRecords = await productQuery.CountAsync();

        var pageNumber = query.PageNumber ?? 1;
        var pageSize = query.PageSize ?? 10;

        var items = await productQuery
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, totalRecords);
    }

    public async Task<Product?> GetByIdAsync(int id)
    {
        return await _context.Products
            .Include(p => p.Category)
            .Include(p => p.Inventory)
            .FirstOrDefaultAsync(p => p.ProductId == id);
    }

    public async Task AddAsync(Product product)
    {
        await _context.Products.AddAsync(product);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Product product)
    {
        _context.Products.Update(product);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(Product product)
    {
        _context.Products.Remove(product);
        await _context.SaveChangesAsync();
    }
}
using ECommerce.Api.Data;
using ECommerce.Api.DTOs.Dashboard;
using ECommerce.Api.Models;
using ECommerce.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Api.Repositories;

public class DashboardRepository : IDashboardRepository
{
    private readonly ApplicationDbContext _context;

    public DashboardRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<int> GetTotalProductsCountAsync()
    {
        return _context.Products.CountAsync();
    }

    public Task<int> GetActiveProductsCountAsync()
    {
        return _context.Products.CountAsync(p => p.IsActive);
    }

    public Task<int> GetTotalCategoriesCountAsync()
    {
        return _context.Categories.CountAsync();
    }

    public Task<int> GetTotalCustomersCountAsync()
    {
        return _context.Users.CountAsync(u => u.Role == UserRole.Customer);
    }

    public async Task<List<OrderStatusBreakdownDto>> GetOrderStatusBreakdownAsync()
    {
        var grouped = await _context.Orders
            .AsNoTracking()
            .GroupBy(o => o.Status)
            .Select(g => new
            {
                Status = g.Key,
                OrderCount = g.Count(),
                TotalAmount = g.Sum(o => o.TotalAmount)
            })
            .ToListAsync();

        return grouped
            .Select(g => new OrderStatusBreakdownDto
            {
                Status = g.Status.ToString(),
                OrderCount = g.OrderCount,
                TotalAmount = g.TotalAmount
            })
            .OrderBy(s => s.Status)
            .ToList();
    }

    public async Task<List<CategorySalesDto>> GetCategorySalesAsync()
    {
        return await _context.OrderItems
            .AsNoTracking()
            .Where(oi => oi.Order.Status != OrderStatus.Cancelled)
            .GroupBy(oi => new
            {
                oi.Product.CategoryId,
                oi.Product.Category.CategoryName
            })
            .Select(g => new CategorySalesDto
            {
                CategoryId = g.Key.CategoryId,
                CategoryName = g.Key.CategoryName,
                UnitsSold = g.Sum(oi => oi.Quantity),
                TotalRevenue = g.Sum(oi => oi.Quantity * oi.UnitPrice)
            })
            .OrderByDescending(c => c.TotalRevenue)
            .ToListAsync();
    }

    public async Task<List<TopProductDto>> GetTopSellingProductsAsync(int count = 5)
    {
        return await _context.OrderItems
            .AsNoTracking()
            .Where(oi => oi.Order.Status != OrderStatus.Cancelled)
            .GroupBy(oi => new
            {
                oi.ProductId,
                oi.Product.ProductName
            })
            .Select(g => new TopProductDto
            {
                ProductId = g.Key.ProductId,
                ProductName = g.Key.ProductName,
                UnitsSold = g.Sum(oi => oi.Quantity),
                TotalRevenue = g.Sum(oi => oi.Quantity * oi.UnitPrice)
            })
            .OrderByDescending(p => p.UnitsSold)
            .ThenByDescending(p => p.TotalRevenue)
            .Take(count)
            .ToListAsync();
    }

    public async Task<List<Inventory>> GetLowStockInventoriesAsync()
    {
        return await _context.Inventories
            .AsNoTracking()
            .Include(i => i.Product)
                .ThenInclude(p => p.Category)
            .Where(i => i.StockQuantity <= i.ReorderLevel)
            .OrderBy(i => i.StockQuantity)
            .ThenBy(i => i.Product.ProductName)
            .ToListAsync();
    }

    public async Task<List<Order>> GetRecentOrdersAsync(int count = 5)
    {
        return await _context.Orders
            .AsNoTracking()
            .Include(o => o.User)
            .OrderByDescending(o => o.OrderDate)
            .ThenByDescending(o => o.OrderId)
            .Take(count)
            .ToListAsync();
    }
}

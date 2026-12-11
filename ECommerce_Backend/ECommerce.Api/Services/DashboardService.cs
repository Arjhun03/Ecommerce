using ECommerce.Api.DTOs.Dashboard;
using ECommerce.Api.Models;
using ECommerce.Api.Repositories.Interfaces;
using ECommerce.Api.Services.Interfaces;

namespace ECommerce.Api.Services;

public class DashboardService : IDashboardService
{
    private readonly IDashboardRepository _dashboardRepository;

    public DashboardService(IDashboardRepository dashboardRepository)
    {
        _dashboardRepository = dashboardRepository;
    }

    public async Task<DashboardSummaryDto> GetSummaryAsync(
        int topProducts = 5,
        int recentOrders = 5)
    {
        if (topProducts < 1 || topProducts > 50)
        {
            throw new ArgumentException("Top products count must be between 1 and 50.");
        }

        if (recentOrders < 1 || recentOrders > 50)
        {
            throw new ArgumentException("Recent orders count must be between 1 and 50.");
        }

        var totalProducts = await _dashboardRepository.GetTotalProductsCountAsync();
        var activeProducts = await _dashboardRepository.GetActiveProductsCountAsync();
        var totalCategories = await _dashboardRepository.GetTotalCategoriesCountAsync();
        var totalCustomers = await _dashboardRepository.GetTotalCustomersCountAsync();
        var statusBreakdown = await _dashboardRepository.GetOrderStatusBreakdownAsync();
        var categorySales = await _dashboardRepository.GetCategorySalesAsync();
        var topSellingProducts = await _dashboardRepository.GetTopSellingProductsAsync(topProducts);
        var lowStockInventories = await _dashboardRepository.GetLowStockInventoriesAsync();
        var recentOrderEntities = await _dashboardRepository.GetRecentOrdersAsync(recentOrders);

        var totalOrders = statusBreakdown.Sum(s => s.OrderCount);
        // Business rule: exclude cancelled orders from recognized revenue
        var totalRevenue = statusBreakdown
            .Where(s => !string.Equals(
                s.Status,
                OrderStatus.Cancelled.ToString(),
                StringComparison.OrdinalIgnoreCase))
            .Sum(s => s.TotalAmount);

        var lowStockDtos = lowStockInventories
            .Select(InventoryService.MapToResponse)
            .ToList();

        var lowStockCount = lowStockDtos.Count(i => i.IsLowStock);
        var outOfStockCount = lowStockDtos.Count(i => i.IsOutOfStock);

        var recentOrderDtos = recentOrderEntities
            .Select(o => new RecentOrderDto
            {
                OrderId = o.OrderId,
                CustomerName = o.User?.FullName ?? o.ShippingFullName,
                OrderDate = o.OrderDate,
                TotalAmount = o.TotalAmount,
                Status = o.Status.ToString()
            })
            .ToList();

        return new DashboardSummaryDto
        {
            TotalProducts = totalProducts,
            ActiveProducts = activeProducts,
            TotalCategories = totalCategories,
            TotalCustomers = totalCustomers,
            TotalOrders = totalOrders,
            TotalRevenue = totalRevenue,
            LowStockCount = lowStockCount,
            OutOfStockCount = outOfStockCount,
            OrdersByStatus = statusBreakdown,
            CategorySales = categorySales,
            TopSellingProducts = topSellingProducts,
            LowStockItems = lowStockDtos,
            RecentOrders = recentOrderDtos
        };
    }
}

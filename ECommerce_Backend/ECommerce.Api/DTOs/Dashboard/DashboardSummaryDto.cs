using ECommerce.Api.DTOs.Inventory;

namespace ECommerce.Api.DTOs.Dashboard;

public class DashboardSummaryDto
{
    public int TotalProducts { get; set; }

    public int ActiveProducts { get; set; }

    public int TotalCategories { get; set; }

    public int TotalCustomers { get; set; }

    public int TotalOrders { get; set; }

    public decimal TotalRevenue { get; set; }

    public int LowStockCount { get; set; }

    public int OutOfStockCount { get; set; }

    public List<OrderStatusBreakdownDto> OrdersByStatus { get; set; } = new();

    public List<CategorySalesDto> CategorySales { get; set; } = new();

    public List<TopProductDto> TopSellingProducts { get; set; } = new();

    public List<InventoryResponseDto> LowStockItems { get; set; } = new();

    public List<RecentOrderDto> RecentOrders { get; set; } = new();
}

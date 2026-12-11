using ECommerce.Api.DTOs.Dashboard;
using ECommerce.Api.Models;

namespace ECommerce.Api.Repositories.Interfaces;

public interface IDashboardRepository
{
    Task<int> GetTotalProductsCountAsync();

    Task<int> GetActiveProductsCountAsync();

    Task<int> GetTotalCategoriesCountAsync();

    Task<int> GetTotalCustomersCountAsync();

    Task<List<OrderStatusBreakdownDto>> GetOrderStatusBreakdownAsync();

    Task<List<CategorySalesDto>> GetCategorySalesAsync();

    Task<List<TopProductDto>> GetTopSellingProductsAsync(int count = 5);

    Task<List<Inventory>> GetLowStockInventoriesAsync();

    Task<List<Order>> GetRecentOrdersAsync(int count = 5);
}

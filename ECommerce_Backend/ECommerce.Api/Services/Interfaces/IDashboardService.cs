using ECommerce.Api.DTOs.Dashboard;

namespace ECommerce.Api.Services.Interfaces;

public interface IDashboardService
{
    Task<DashboardSummaryDto> GetSummaryAsync(int topProducts = 5, int recentOrders = 5);
}

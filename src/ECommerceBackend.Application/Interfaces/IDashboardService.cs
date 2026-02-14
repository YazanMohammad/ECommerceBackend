using ECommerceBackend.Application.DTOs.Dashboard;

namespace ECommerceBackend.Application.Interfaces;

public interface IDashboardService
{
    Task<DashboardStatsDto> GetStatsAsync();
    Task<RevenueChartDto> GetRevenueChartAsync(int days = 30);
    Task<List<TopProductDto>> GetTopProductsAsync(int count = 10);
    Task<List<OrderStatusCountDto>> GetOrdersByStatusAsync();
    Task<List<RecentOrderDto>> GetRecentOrdersAsync(int count = 10);
}

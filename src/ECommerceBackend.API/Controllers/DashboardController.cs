using ECommerceBackend.Application.Common;
using ECommerceBackend.Application.DTOs.Dashboard;
using ECommerceBackend.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceBackend.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _dashboardService;

    public DashboardController(IDashboardService dashboardService) => _dashboardService = dashboardService;

    [HttpGet("stats")]
    public async Task<ActionResult<ApiResponse<DashboardStatsDto>>> GetStats()
    {
        var result = await _dashboardService.GetStatsAsync();
        return Ok(ApiResponse<DashboardStatsDto>.SuccessResponse(result));
    }

    [HttpGet("revenue-chart")]
    public async Task<ActionResult<ApiResponse<RevenueChartDto>>> GetRevenueChart([FromQuery] int days = 30)
    {
        var result = await _dashboardService.GetRevenueChartAsync(days);
        return Ok(ApiResponse<RevenueChartDto>.SuccessResponse(result));
    }

    [HttpGet("top-products")]
    public async Task<ActionResult<ApiResponse<List<TopProductDto>>>> GetTopProducts([FromQuery] int count = 10)
    {
        var result = await _dashboardService.GetTopProductsAsync(count);
        return Ok(ApiResponse<List<TopProductDto>>.SuccessResponse(result));
    }

    [HttpGet("orders-by-status")]
    public async Task<ActionResult<ApiResponse<List<OrderStatusCountDto>>>> GetOrdersByStatus()
    {
        var result = await _dashboardService.GetOrdersByStatusAsync();
        return Ok(ApiResponse<List<OrderStatusCountDto>>.SuccessResponse(result));
    }

    [HttpGet("recent-orders")]
    public async Task<ActionResult<ApiResponse<List<RecentOrderDto>>>> GetRecentOrders([FromQuery] int count = 10)
    {
        var result = await _dashboardService.GetRecentOrdersAsync(count);
        return Ok(ApiResponse<List<RecentOrderDto>>.SuccessResponse(result));
    }
}

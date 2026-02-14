using ECommerceBackend.Application.DTOs.Dashboard;
using ECommerceBackend.Application.Interfaces;
using ECommerceBackend.Domain.Entities;
using ECommerceBackend.Domain.Enums;
using ECommerceBackend.Domain.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ECommerceBackend.Application.Services;

public class DashboardService : IDashboardService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly UserManager<ApplicationUser> _userManager;

    public DashboardService(IUnitOfWork unitOfWork, UserManager<ApplicationUser> userManager)
    {
        _unitOfWork = unitOfWork;
        _userManager = userManager;
    }

    public async Task<DashboardStatsDto> GetStatsAsync()
    {
        var today = DateTime.UtcNow.Date;

        var totalRevenue = await _unitOfWork.Repository<Order>().Query()
            .Where(o => o.Status != OrderStatus.Cancelled && o.Status != OrderStatus.Refunded)
            .SumAsync(o => o.TotalAmount);

        var totalOrders = await _unitOfWork.Repository<Order>().Query().CountAsync();
        var totalCustomers = await _userManager.Users.CountAsync();
        var totalProducts = await _unitOfWork.Repository<Product>().Query().CountAsync();

        var pendingOrders = await _unitOfWork.Repository<Order>().Query()
            .CountAsync(o => o.Status == OrderStatus.Pending);

        var lowStockProducts = await _unitOfWork.Repository<Product>().Query()
            .CountAsync(p => p.TrackInventory && p.StockQuantity <= p.LowStockThreshold);

        var revenueToday = await _unitOfWork.Repository<Order>().Query()
            .Where(o => o.CreatedAt >= today && o.Status != OrderStatus.Cancelled && o.Status != OrderStatus.Refunded)
            .SumAsync(o => o.TotalAmount);

        var ordersToday = await _unitOfWork.Repository<Order>().Query()
            .CountAsync(o => o.CreatedAt >= today);

        return new DashboardStatsDto
        {
            TotalRevenue = totalRevenue,
            TotalOrders = totalOrders,
            TotalCustomers = totalCustomers,
            TotalProducts = totalProducts,
            PendingOrders = pendingOrders,
            LowStockProducts = lowStockProducts,
            RevenueToday = revenueToday,
            OrdersToday = ordersToday
        };
    }

    public async Task<RevenueChartDto> GetRevenueChartAsync(int days = 30)
    {
        var startDate = DateTime.UtcNow.Date.AddDays(-days);
        var orders = await _unitOfWork.Repository<Order>().Query()
            .Where(o => o.CreatedAt >= startDate && o.Status != OrderStatus.Cancelled && o.Status != OrderStatus.Refunded)
            .GroupBy(o => o.CreatedAt.Date)
            .Select(g => new { Date = g.Key, Revenue = g.Sum(o => o.TotalAmount) })
            .OrderBy(x => x.Date)
            .ToListAsync();

        var labels = new List<string>();
        var values = new List<decimal>();

        for (var date = startDate; date <= DateTime.UtcNow.Date; date = date.AddDays(1))
        {
            labels.Add(date.ToString("MMM dd"));
            values.Add(orders.FirstOrDefault(o => o.Date == date)?.Revenue ?? 0);
        }

        return new RevenueChartDto { Labels = labels, Values = values };
    }

    public async Task<List<TopProductDto>> GetTopProductsAsync(int count = 10)
    {
        return await _unitOfWork.Repository<OrderItem>().Query()
            .GroupBy(oi => new { oi.ProductId, oi.ProductName })
            .Select(g => new TopProductDto
            {
                ProductId = g.Key.ProductId,
                ProductName = g.Key.ProductName,
                TotalSold = g.Sum(oi => oi.Quantity),
                TotalRevenue = g.Sum(oi => oi.TotalPrice)
            })
            .OrderByDescending(x => x.TotalRevenue)
            .Take(count)
            .ToListAsync();
    }

    public async Task<List<OrderStatusCountDto>> GetOrdersByStatusAsync()
    {
        return await _unitOfWork.Repository<Order>().Query()
            .GroupBy(o => o.Status)
            .Select(g => new OrderStatusCountDto
            {
                Status = g.Key.ToString(),
                Count = g.Count()
            })
            .ToListAsync();
    }

    public async Task<List<RecentOrderDto>> GetRecentOrdersAsync(int count = 10)
    {
        return await _unitOfWork.Repository<Order>().Query()
            .Include(o => o.User)
            .OrderByDescending(o => o.CreatedAt)
            .Take(count)
            .Select(o => new RecentOrderDto
            {
                OrderNumber = o.OrderNumber,
                CustomerName = $"{o.User.FirstName} {o.User.LastName}",
                TotalAmount = o.TotalAmount,
                Status = o.Status.ToString(),
                CreatedAt = o.CreatedAt
            })
            .ToListAsync();
    }
}

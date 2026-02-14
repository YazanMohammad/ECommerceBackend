using ECommerceBackend.Application.Common;
using ECommerceBackend.Application.DTOs.Orders;

namespace ECommerceBackend.Application.Interfaces;

public interface IOrderService
{
    Task<PagedResult<OrderDto>> GetOrdersAsync(QueryParameters parameters, string? userId = null);
    Task<OrderDetailDto?> GetOrderByIdAsync(int id, string? userId = null);
    Task<OrderDto> CreateOrderAsync(CreateOrderDto dto, string userId);
    Task<OrderDto> UpdateOrderStatusAsync(int id, UpdateOrderStatusDto dto);
}

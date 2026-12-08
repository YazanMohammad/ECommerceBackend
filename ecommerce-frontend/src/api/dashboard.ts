import client from './client';
import type {
    ApiResponse, DashboardStatsDto, RevenueChartDto,
    TopProductDto, OrderStatusCountDto, RecentOrderDto,
} from '../types';

export const dashboardApi = {
    getStats: () =>
        client.get<ApiResponse<DashboardStatsDto>>('/dashboard/stats').then((r) => r.data),

    getRevenueChart: (days = 30) =>
        client.get<ApiResponse<RevenueChartDto>>('/dashboard/revenue-chart', { params: { days } }).then((r) => r.data),

    getTopProducts: (count = 10) =>
        client.get<ApiResponse<TopProductDto[]>>('/dashboard/top-products', { params: { count } }).then((r) => r.data),

    getOrdersByStatus: () =>
        client.get<ApiResponse<OrderStatusCountDto[]>>('/dashboard/orders-by-status').then((r) => r.data),

    getRecentOrders: (count = 10) =>
        client.get<ApiResponse<RecentOrderDto[]>>('/dashboard/recent-orders', { params: { count } }).then((r) => r.data),
};

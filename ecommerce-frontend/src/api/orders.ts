import client from './client';
import type {
    ApiResponse, PagedResult, OrderDto, OrderDetailDto,
    QueryParameters, CreateOrderDto, UpdateOrderStatusDto,
} from '../types';

export const ordersApi = {
    getAll: (params?: QueryParameters) =>
        client.get<ApiResponse<PagedResult<OrderDto>>>('/orders', { params }).then((r) => r.data),

    getById: (id: number) =>
        client.get<ApiResponse<OrderDetailDto>>(`/orders/${id}`).then((r) => r.data),

    create: (dto: CreateOrderDto) =>
        client.post<ApiResponse<OrderDto>>('/orders', dto).then((r) => r.data),

    updateStatus: (id: number, dto: UpdateOrderStatusDto) =>
        client.put<ApiResponse<OrderDto>>(`/orders/${id}/status`, dto).then((r) => r.data),
};

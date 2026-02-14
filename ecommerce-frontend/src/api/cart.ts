import client from './client';
import type { ApiResponse, CartDto, AddToCartDto, UpdateCartItemDto } from '../types';

export const cartApi = {
    get: () =>
        client.get<ApiResponse<CartDto>>('/cart').then((r) => r.data),

    addItem: (dto: AddToCartDto) =>
        client.post<ApiResponse<CartDto>>('/cart/add-item', dto).then((r) => r.data),

    updateItem: (cartItemId: number, dto: UpdateCartItemDto) =>
        client.put<ApiResponse<CartDto>>(`/cart/update-item/${cartItemId}`, dto).then((r) => r.data),

    removeItem: (cartItemId: number) =>
        client.delete<ApiResponse<CartDto>>(`/cart/remove-item/${cartItemId}`).then((r) => r.data),

    clear: () =>
        client.delete<ApiResponse<string>>('/cart/clear').then((r) => r.data),
};

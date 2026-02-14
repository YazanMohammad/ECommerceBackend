import client from './client';
import type { ApiResponse, AddressDto, CreateAddressDto } from '../types';

export const addressesApi = {
    getAll: () =>
        client.get<ApiResponse<AddressDto[]>>('/addresses').then((r) => r.data),

    getById: (id: number) =>
        client.get<ApiResponse<AddressDto>>(`/addresses/${id}`).then((r) => r.data),

    create: (dto: CreateAddressDto) =>
        client.post<ApiResponse<AddressDto>>('/addresses', dto).then((r) => r.data),

    update: (id: number, dto: CreateAddressDto) =>
        client.put<ApiResponse<AddressDto>>(`/addresses/${id}`, dto).then((r) => r.data),

    delete: (id: number) =>
        client.delete<ApiResponse<string>>(`/addresses/${id}`).then((r) => r.data),
};

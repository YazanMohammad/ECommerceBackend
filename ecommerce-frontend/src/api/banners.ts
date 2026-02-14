import client from './client';
import type { ApiResponse, BannerDto, CreateBannerDto } from '../types';

export const bannersApi = {
    getActive: (position?: string) =>
        client.get<ApiResponse<BannerDto[]>>('/banners/active', { params: { position } }).then((r) => r.data),

    getAll: () =>
        client.get<ApiResponse<BannerDto[]>>('/banners').then((r) => r.data),

    getById: (id: number) =>
        client.get<ApiResponse<BannerDto>>(`/banners/${id}`).then((r) => r.data),

    create: (dto: CreateBannerDto) =>
        client.post<ApiResponse<BannerDto>>('/banners', dto).then((r) => r.data),

    update: (id: number, dto: CreateBannerDto) =>
        client.put<ApiResponse<BannerDto>>(`/banners/${id}`, dto).then((r) => r.data),

    delete: (id: number) =>
        client.delete<ApiResponse<string>>(`/banners/${id}`).then((r) => r.data),
};

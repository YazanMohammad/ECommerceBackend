import client from './client';
import type { ApiResponse, CategoryDto, CategoryTreeDto, CreateCategoryDto } from '../types';

export const categoriesApi = {
    getAll: () =>
        client.get<ApiResponse<CategoryDto[]>>('/categories').then((r) => r.data),

    getTree: () =>
        client.get<ApiResponse<CategoryTreeDto[]>>('/categories/tree').then((r) => r.data),

    getById: (id: number) =>
        client.get<ApiResponse<CategoryDto>>(`/categories/${id}`).then((r) => r.data),

    create: (dto: CreateCategoryDto) =>
        client.post<ApiResponse<CategoryDto>>('/categories', dto).then((r) => r.data),

    update: (id: number, dto: CreateCategoryDto) =>
        client.put<ApiResponse<CategoryDto>>(`/categories/${id}`, dto).then((r) => r.data),

    delete: (id: number) =>
        client.delete<ApiResponse<string>>(`/categories/${id}`).then((r) => r.data),
};

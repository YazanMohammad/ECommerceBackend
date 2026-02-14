import client from './client';
import type {
    ApiResponse, PagedResult, ProductDto, ProductDetailDto,
    ProductQueryParameters, CreateProductDto,
} from '../types';

export const productsApi = {
    getAll: (params?: ProductQueryParameters) =>
        client.get<ApiResponse<PagedResult<ProductDto>>>('/products', { params }).then((r) => r.data),

    getById: (id: number) =>
        client.get<ApiResponse<ProductDetailDto>>(`/products/${id}`).then((r) => r.data),

    getBySlug: (slug: string) =>
        client.get<ApiResponse<ProductDetailDto>>(`/products/slug/${slug}`).then((r) => r.data),

    create: (dto: CreateProductDto) =>
        client.post<ApiResponse<ProductDto>>('/products', dto).then((r) => r.data),

    update: (id: number, dto: CreateProductDto) =>
        client.put<ApiResponse<ProductDto>>(`/products/${id}`, dto).then((r) => r.data),

    delete: (id: number) =>
        client.delete<ApiResponse<string>>(`/products/${id}`).then((r) => r.data),
};

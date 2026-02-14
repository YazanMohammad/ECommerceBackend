import client from './client';
import type { ApiResponse, PagedResult, ReviewDto, CreateReviewDto, QueryParameters } from '../types';

export const reviewsApi = {
    getByProduct: (productId: number, params?: QueryParameters) =>
        client.get<ApiResponse<PagedResult<ReviewDto>>>(`/reviews/product/${productId}`, { params }).then((r) => r.data),

    getAll: (params?: QueryParameters & { isApproved?: boolean }) =>
        client.get<ApiResponse<PagedResult<ReviewDto>>>('/reviews', { params }).then((r) => r.data),

    create: (dto: CreateReviewDto) =>
        client.post<ApiResponse<ReviewDto>>('/reviews', dto).then((r) => r.data),

    approve: (id: number) =>
        client.put<ApiResponse<ReviewDto>>(`/reviews/approve/${id}`).then((r) => r.data),

    delete: (id: number) =>
        client.delete<ApiResponse<string>>(`/reviews/${id}`).then((r) => r.data),
};

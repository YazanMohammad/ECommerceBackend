import client from './client';
import type {
    ApiResponse, PagedResult, CouponDto, CreateCouponDto,
    ValidateCouponDto, CouponValidationResult, QueryParameters,
} from '../types';

// Date-only form selections mean midnight UTC, not local server time.
const withUtcDates = (dto: CreateCouponDto): CreateCouponDto => ({
    ...dto,
    startDate: new Date(dto.startDate).toISOString(),
    endDate: new Date(dto.endDate).toISOString(),
});

export const couponsApi = {
    getAll: (params?: QueryParameters) =>
        client.get<ApiResponse<PagedResult<CouponDto>>>('/coupons', { params }).then((r) => r.data),

    getById: (id: number) =>
        client.get<ApiResponse<CouponDto>>(`/coupons/${id}`).then((r) => r.data),

    create: (dto: CreateCouponDto) =>
        client.post<ApiResponse<CouponDto>>('/coupons', withUtcDates(dto)).then((r) => r.data),

    update: (id: number, dto: CreateCouponDto) =>
        client.put<ApiResponse<CouponDto>>(`/coupons/${id}`, withUtcDates(dto)).then((r) => r.data),

    delete: (id: number) =>
        client.delete<ApiResponse<string>>(`/coupons/${id}`).then((r) => r.data),

    validate: (dto: ValidateCouponDto) =>
        client.post<ApiResponse<CouponValidationResult>>('/coupons/validate', dto).then((r) => r.data),
};

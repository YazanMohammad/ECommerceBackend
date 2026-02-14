using ECommerceBackend.Application.Common;
using ECommerceBackend.Application.DTOs.Coupons;

namespace ECommerceBackend.Application.Interfaces;

public interface ICouponService
{
    Task<PagedResult<CouponDto>> GetCouponsAsync(QueryParameters parameters);
    Task<CouponDto?> GetCouponByIdAsync(int id);
    Task<CouponDto> CreateCouponAsync(CreateCouponDto dto);
    Task<CouponDto> UpdateCouponAsync(int id, CreateCouponDto dto);
    Task DeleteCouponAsync(int id);
    Task<CouponValidationResult> ValidateCouponAsync(ValidateCouponDto dto);
}

using AutoMapper;
using ECommerceBackend.Application.Common;
using ECommerceBackend.Application.DTOs.Coupons;
using ECommerceBackend.Application.Interfaces;
using ECommerceBackend.Domain.Entities;
using ECommerceBackend.Domain.Enums;
using ECommerceBackend.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ECommerceBackend.Application.Services;

public class CouponService : ICouponService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public CouponService(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<PagedResult<CouponDto>> GetCouponsAsync(QueryParameters parameters)
    {
        var query = _unitOfWork.Repository<Coupon>().Query()
            .OrderByDescending(c => c.CreatedAt);

        if (!string.IsNullOrWhiteSpace(parameters.Search))
            query = (IOrderedQueryable<Coupon>)query.Where(c => c.Code.Contains(parameters.Search));

        var totalCount = await query.CountAsync();
        var items = await query
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync();

        return new PagedResult<CouponDto>
        {
            Items = _mapper.Map<List<CouponDto>>(items),
            TotalCount = totalCount,
            Page = parameters.Page,
            PageSize = parameters.PageSize
        };
    }

    public async Task<CouponDto?> GetCouponByIdAsync(int id)
    {
        var coupon = await _unitOfWork.Repository<Coupon>().GetByIdAsync(id);
        return coupon == null ? null : _mapper.Map<CouponDto>(coupon);
    }

    public async Task<CouponDto> CreateCouponAsync(CreateCouponDto dto)
    {
        var existing = await _unitOfWork.Repository<Coupon>().Query()
            .AnyAsync(c => c.Code == dto.Code);
        if (existing)
            throw new BadRequestException($"Coupon code '{dto.Code}' already exists.");

        var coupon = _mapper.Map<Coupon>(dto);
        await _unitOfWork.Repository<Coupon>().AddAsync(coupon);
        await _unitOfWork.SaveChangesAsync();

        return _mapper.Map<CouponDto>(coupon);
    }

    public async Task<CouponDto> UpdateCouponAsync(int id, CreateCouponDto dto)
    {
        var coupon = await _unitOfWork.Repository<Coupon>().GetByIdAsync(id)
            ?? throw new NotFoundException(nameof(Coupon), id);

        coupon.Code = dto.Code;
        coupon.Description = dto.Description;
        coupon.DiscountType = dto.DiscountType;
        coupon.DiscountValue = dto.DiscountValue;
        coupon.MinimumOrderAmount = dto.MinimumOrderAmount;
        coupon.MaximumDiscountAmount = dto.MaximumDiscountAmount;
        coupon.StartDate = dto.StartDate;
        coupon.EndDate = dto.EndDate;
        coupon.UsageLimit = dto.UsageLimit;
        coupon.IsActive = dto.IsActive;

        await _unitOfWork.Repository<Coupon>().UpdateAsync(coupon);
        await _unitOfWork.SaveChangesAsync();

        return _mapper.Map<CouponDto>(coupon);
    }

    public async Task DeleteCouponAsync(int id)
    {
        var coupon = await _unitOfWork.Repository<Coupon>().GetByIdAsync(id)
            ?? throw new NotFoundException(nameof(Coupon), id);

        await _unitOfWork.Repository<Coupon>().DeleteAsync(coupon);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task<CouponValidationResult> ValidateCouponAsync(ValidateCouponDto dto)
    {
        var coupon = await _unitOfWork.Repository<Coupon>().Query()
            .FirstOrDefaultAsync(c => c.Code == dto.Code);

        if (coupon == null)
            return new CouponValidationResult { IsValid = false, Message = "Coupon not found." };
        if (!coupon.IsActive)
            return new CouponValidationResult { IsValid = false, Message = "Coupon is not active." };
        if (DateTime.UtcNow < coupon.StartDate || DateTime.UtcNow > coupon.EndDate)
            return new CouponValidationResult { IsValid = false, Message = "Coupon has expired." };
        if (coupon.UsageLimit.HasValue && coupon.TimesUsed >= coupon.UsageLimit.Value)
            return new CouponValidationResult { IsValid = false, Message = "Coupon usage limit reached." };
        if (coupon.MinimumOrderAmount.HasValue && dto.OrderTotal < coupon.MinimumOrderAmount.Value)
            return new CouponValidationResult { IsValid = false, Message = $"Minimum order amount is {coupon.MinimumOrderAmount:C}." };

        var discountAmount = coupon.DiscountType switch
        {
            DiscountType.Percentage => dto.OrderTotal * (coupon.DiscountValue / 100m),
            DiscountType.FixedAmount => coupon.DiscountValue,
            DiscountType.FreeShipping => 0m,
            _ => 0m
        };

        if (coupon.MaximumDiscountAmount.HasValue && discountAmount > coupon.MaximumDiscountAmount.Value)
            discountAmount = coupon.MaximumDiscountAmount.Value;

        return new CouponValidationResult
        {
            IsValid = true,
            Message = "Coupon applied successfully.",
            DiscountAmount = discountAmount
        };
    }
}

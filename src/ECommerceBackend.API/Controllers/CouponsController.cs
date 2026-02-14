using ECommerceBackend.Application.Common;
using ECommerceBackend.Application.DTOs.Coupons;
using ECommerceBackend.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceBackend.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CouponsController : ControllerBase
{
    private readonly ICouponService _couponService;

    public CouponsController(ICouponService couponService) => _couponService = couponService;

    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<CouponDto>>>> GetCoupons(
        [FromQuery] QueryParameters parameters)
    {
        var result = await _couponService.GetCouponsAsync(parameters);
        return Ok(ApiResponse<PagedResult<CouponDto>>.SuccessResponse(result));
    }

    [Authorize(Roles = "Admin")]
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiResponse<CouponDto>>> GetCoupon(int id)
    {
        var result = await _couponService.GetCouponByIdAsync(id);
        if (result == null) return NotFound(ApiResponse<CouponDto>.FailResponse("Coupon not found."));
        return Ok(ApiResponse<CouponDto>.SuccessResponse(result));
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<ActionResult<ApiResponse<CouponDto>>> CreateCoupon(CreateCouponDto dto)
    {
        var result = await _couponService.CreateCouponAsync(dto);
        return CreatedAtAction(nameof(GetCoupon), new { id = result.Id },
            ApiResponse<CouponDto>.SuccessResponse(result, "Coupon created."));
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("{id:int}")]
    public async Task<ActionResult<ApiResponse<CouponDto>>> UpdateCoupon(int id, CreateCouponDto dto)
    {
        var result = await _couponService.UpdateCouponAsync(id, dto);
        return Ok(ApiResponse<CouponDto>.SuccessResponse(result, "Coupon updated."));
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:int}")]
    public async Task<ActionResult<ApiResponse<string>>> DeleteCoupon(int id)
    {
        await _couponService.DeleteCouponAsync(id);
        return Ok(ApiResponse<string>.SuccessResponse("Coupon deleted."));
    }

    [Authorize]
    [HttpPost("validate")]
    public async Task<ActionResult<ApiResponse<CouponValidationResult>>> ValidateCoupon(ValidateCouponDto dto)
    {
        var result = await _couponService.ValidateCouponAsync(dto);
        return Ok(ApiResponse<CouponValidationResult>.SuccessResponse(result));
    }
}

using ECommerceBackend.Application.Common;
using ECommerceBackend.Application.DTOs.Banners;
using ECommerceBackend.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceBackend.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BannersController : ControllerBase
{
    private readonly IBannerService _bannerService;

    public BannersController(IBannerService bannerService) => _bannerService = bannerService;

    [HttpGet("active")]
    [ResponseCache(Duration = 60)]
    public async Task<ActionResult<ApiResponse<List<BannerDto>>>> GetActiveBanners([FromQuery] string? position)
    {
        var result = await _bannerService.GetActiveBannersAsync(position);
        return Ok(ApiResponse<List<BannerDto>>.SuccessResponse(result));
    }

    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<BannerDto>>>> GetAllBanners()
    {
        var result = await _bannerService.GetAllBannersAsync();
        return Ok(ApiResponse<List<BannerDto>>.SuccessResponse(result));
    }

    [Authorize(Roles = "Admin")]
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiResponse<BannerDto>>> GetBanner(int id)
    {
        var result = await _bannerService.GetBannerByIdAsync(id);
        if (result == null) return NotFound(ApiResponse<BannerDto>.FailResponse("Banner not found."));
        return Ok(ApiResponse<BannerDto>.SuccessResponse(result));
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<ActionResult<ApiResponse<BannerDto>>> CreateBanner(CreateBannerDto dto)
    {
        var result = await _bannerService.CreateBannerAsync(dto);
        return CreatedAtAction(nameof(GetBanner), new { id = result.Id },
            ApiResponse<BannerDto>.SuccessResponse(result, "Banner created."));
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("{id:int}")]
    public async Task<ActionResult<ApiResponse<BannerDto>>> UpdateBanner(int id, CreateBannerDto dto)
    {
        var result = await _bannerService.UpdateBannerAsync(id, dto);
        return Ok(ApiResponse<BannerDto>.SuccessResponse(result, "Banner updated."));
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:int}")]
    public async Task<ActionResult<ApiResponse<string>>> DeleteBanner(int id)
    {
        await _bannerService.DeleteBannerAsync(id);
        return Ok(ApiResponse<string>.SuccessResponse("Banner deleted."));
    }
}

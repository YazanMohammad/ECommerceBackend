using ECommerceBackend.Application.Common;
using ECommerceBackend.Application.DTOs.Settings;
using ECommerceBackend.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceBackend.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SettingsController : ControllerBase
{
    private readonly ISiteSettingService _settingService;

    public SettingsController(ISiteSettingService settingService) => _settingService = settingService;

    [HttpGet("public")]
    [ResponseCache(Duration = 300)]
    public async Task<ActionResult<ApiResponse<List<SiteSettingDto>>>> GetPublicSettings()
    {
        var result = await _settingService.GetPublicSettingsAsync();
        return Ok(ApiResponse<List<SiteSettingDto>>.SuccessResponse(result));
    }

    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<SiteSettingDto>>>> GetAllSettings()
    {
        var result = await _settingService.GetAllSettingsAsync();
        return Ok(ApiResponse<List<SiteSettingDto>>.SuccessResponse(result));
    }

    [Authorize(Roles = "Admin")]
    [HttpGet("group/{group}")]
    public async Task<ActionResult<ApiResponse<List<SiteSettingDto>>>> GetByGroup(string group)
    {
        var result = await _settingService.GetSettingsByGroupAsync(group);
        return Ok(ApiResponse<List<SiteSettingDto>>.SuccessResponse(result));
    }

    [Authorize(Roles = "Admin")]
    [HttpPut]
    public async Task<ActionResult<ApiResponse<string>>> UpdateSettings(UpdateSettingsBatchDto dto)
    {
        await _settingService.UpdateSettingsAsync(dto);
        return Ok(ApiResponse<string>.SuccessResponse("Settings updated."));
    }
}

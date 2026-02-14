using ECommerceBackend.Application.DTOs.Settings;

namespace ECommerceBackend.Application.Interfaces;

public interface ISiteSettingService
{
    Task<List<SiteSettingDto>> GetAllSettingsAsync();
    Task<List<SiteSettingDto>> GetPublicSettingsAsync();
    Task<List<SiteSettingDto>> GetSettingsByGroupAsync(string group);
    Task<SiteSettingDto?> GetSettingByKeyAsync(string key);
    Task UpdateSettingsAsync(UpdateSettingsBatchDto dto);
}

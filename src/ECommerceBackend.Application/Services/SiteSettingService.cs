using AutoMapper;
using ECommerceBackend.Application.DTOs.Settings;
using ECommerceBackend.Application.Interfaces;
using ECommerceBackend.Domain.Entities;
using ECommerceBackend.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ECommerceBackend.Application.Services;

public class SiteSettingService : ISiteSettingService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ICacheService _cache;

    public SiteSettingService(IUnitOfWork unitOfWork, IMapper mapper, ICacheService cache)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _cache = cache;
    }

    public async Task<List<SiteSettingDto>> GetAllSettingsAsync()
    {
        var settings = await _unitOfWork.Repository<SiteSetting>().Query()
            .OrderBy(s => s.Group).ThenBy(s => s.Key)
            .ToListAsync();
        return _mapper.Map<List<SiteSettingDto>>(settings);
    }

    public async Task<List<SiteSettingDto>> GetPublicSettingsAsync()
    {
        var cached = await _cache.GetAsync<List<SiteSettingDto>>("settings:public");
        if (cached != null) return cached;

        var settings = await _unitOfWork.Repository<SiteSetting>().Query()
            .Where(s => s.IsPublic)
            .OrderBy(s => s.Group)
            .ToListAsync();

        var result = _mapper.Map<List<SiteSettingDto>>(settings);
        await _cache.SetAsync("settings:public", result, 10);
        return result;
    }

    public async Task<List<SiteSettingDto>> GetSettingsByGroupAsync(string group)
    {
        var settings = await _unitOfWork.Repository<SiteSetting>().Query()
            .Where(s => s.Group == group)
            .OrderBy(s => s.Key)
            .ToListAsync();
        return _mapper.Map<List<SiteSettingDto>>(settings);
    }

    public async Task<SiteSettingDto?> GetSettingByKeyAsync(string key)
    {
        var setting = await _unitOfWork.Repository<SiteSetting>().Query()
            .FirstOrDefaultAsync(s => s.Key == key);
        return setting == null ? null : _mapper.Map<SiteSettingDto>(setting);
    }

    public async Task UpdateSettingsAsync(UpdateSettingsBatchDto dto)
    {
        foreach (var update in dto.Settings)
        {
            var setting = await _unitOfWork.Repository<SiteSetting>().Query()
                .FirstOrDefaultAsync(s => s.Key == update.Key);

            if (setting != null)
            {
                setting.Value = update.Value;
                await _unitOfWork.Repository<SiteSetting>().UpdateAsync(setting);
            }
        }

        await _unitOfWork.SaveChangesAsync();
        await _cache.RemoveAsync("settings:public");
    }
}

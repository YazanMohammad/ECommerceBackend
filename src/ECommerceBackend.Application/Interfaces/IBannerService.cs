using ECommerceBackend.Application.DTOs.Banners;

namespace ECommerceBackend.Application.Interfaces;

public interface IBannerService
{
    Task<List<BannerDto>> GetActiveBannersAsync(string? position = null);
    Task<List<BannerDto>> GetAllBannersAsync();
    Task<BannerDto?> GetBannerByIdAsync(int id);
    Task<BannerDto> CreateBannerAsync(CreateBannerDto dto);
    Task<BannerDto> UpdateBannerAsync(int id, CreateBannerDto dto);
    Task DeleteBannerAsync(int id);
}

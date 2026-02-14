using AutoMapper;
using ECommerceBackend.Application.Common;
using ECommerceBackend.Application.DTOs.Banners;
using ECommerceBackend.Application.Interfaces;
using ECommerceBackend.Domain.Entities;
using ECommerceBackend.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ECommerceBackend.Application.Services;

public class BannerService : IBannerService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public BannerService(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<List<BannerDto>> GetActiveBannersAsync(string? position = null)
    {
        var query = _unitOfWork.Repository<Banner>().Query()
            .Where(b => b.IsActive)
            .Where(b => b.StartDate == null || b.StartDate <= DateTime.UtcNow)
            .Where(b => b.EndDate == null || b.EndDate >= DateTime.UtcNow);

        if (!string.IsNullOrWhiteSpace(position))
            query = query.Where(b => b.Position == position);

        var banners = await query.OrderBy(b => b.DisplayOrder).ToListAsync();
        return _mapper.Map<List<BannerDto>>(banners);
    }

    public async Task<List<BannerDto>> GetAllBannersAsync()
    {
        var banners = await _unitOfWork.Repository<Banner>().Query()
            .OrderBy(b => b.DisplayOrder)
            .ToListAsync();
        return _mapper.Map<List<BannerDto>>(banners);
    }

    public async Task<BannerDto?> GetBannerByIdAsync(int id)
    {
        var banner = await _unitOfWork.Repository<Banner>().GetByIdAsync(id);
        return banner == null ? null : _mapper.Map<BannerDto>(banner);
    }

    public async Task<BannerDto> CreateBannerAsync(CreateBannerDto dto)
    {
        var banner = _mapper.Map<Banner>(dto);
        await _unitOfWork.Repository<Banner>().AddAsync(banner);
        await _unitOfWork.SaveChangesAsync();
        return _mapper.Map<BannerDto>(banner);
    }

    public async Task<BannerDto> UpdateBannerAsync(int id, CreateBannerDto dto)
    {
        var banner = await _unitOfWork.Repository<Banner>().GetByIdAsync(id)
            ?? throw new NotFoundException(nameof(Banner), id);

        banner.Title = dto.Title;
        banner.Subtitle = dto.Subtitle;
        banner.ImageUrl = dto.ImageUrl;
        banner.LinkUrl = dto.LinkUrl;
        banner.DisplayOrder = dto.DisplayOrder;
        banner.IsActive = dto.IsActive;
        banner.Position = dto.Position;
        banner.StartDate = dto.StartDate;
        banner.EndDate = dto.EndDate;

        await _unitOfWork.Repository<Banner>().UpdateAsync(banner);
        await _unitOfWork.SaveChangesAsync();
        return _mapper.Map<BannerDto>(banner);
    }

    public async Task DeleteBannerAsync(int id)
    {
        var banner = await _unitOfWork.Repository<Banner>().GetByIdAsync(id)
            ?? throw new NotFoundException(nameof(Banner), id);

        await _unitOfWork.Repository<Banner>().DeleteAsync(banner);
        await _unitOfWork.SaveChangesAsync();
    }
}

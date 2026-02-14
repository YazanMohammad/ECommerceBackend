using AutoMapper;
using ECommerceBackend.Application.Common;
using ECommerceBackend.Application.DTOs.Reviews;
using ECommerceBackend.Application.Interfaces;
using ECommerceBackend.Domain.Entities;
using ECommerceBackend.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ECommerceBackend.Application.Services;

public class ReviewService : IReviewService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public ReviewService(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<PagedResult<ReviewDto>> GetProductReviewsAsync(int productId, QueryParameters parameters)
    {
        var query = _unitOfWork.Repository<Review>().Query()
            .Include(r => r.User)
            .Include(r => r.Product)
            .Where(r => r.ProductId == productId && r.IsApproved)
            .OrderByDescending(r => r.CreatedAt);

        var totalCount = await query.CountAsync();
        var items = await query
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync();

        return new PagedResult<ReviewDto>
        {
            Items = _mapper.Map<List<ReviewDto>>(items),
            TotalCount = totalCount,
            Page = parameters.Page,
            PageSize = parameters.PageSize
        };
    }

    public async Task<PagedResult<ReviewDto>> GetAllReviewsAsync(QueryParameters parameters, bool? isApproved = null)
    {
        var query = _unitOfWork.Repository<Review>().Query()
            .Include(r => r.User)
            .Include(r => r.Product)
            .AsQueryable();

        if (isApproved.HasValue)
            query = query.Where(r => r.IsApproved == isApproved.Value);

        query = query.OrderByDescending(r => r.CreatedAt);

        var totalCount = await query.CountAsync();
        var items = await query
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync();

        return new PagedResult<ReviewDto>
        {
            Items = _mapper.Map<List<ReviewDto>>(items),
            TotalCount = totalCount,
            Page = parameters.Page,
            PageSize = parameters.PageSize
        };
    }

    public async Task<ReviewDto> CreateReviewAsync(CreateReviewDto dto, string userId)
    {
        var existing = await _unitOfWork.Repository<Review>().Query()
            .AnyAsync(r => r.ProductId == dto.ProductId && r.UserId == userId);

        if (existing)
            throw new BadRequestException("You have already reviewed this product.");

        var review = new Review
        {
            ProductId = dto.ProductId,
            UserId = userId,
            Rating = dto.Rating,
            Title = dto.Title,
            Comment = dto.Comment,
            IsApproved = false
        };

        await _unitOfWork.Repository<Review>().AddAsync(review);
        await _unitOfWork.SaveChangesAsync();

        var created = await _unitOfWork.Repository<Review>().Query()
            .Include(r => r.User)
            .Include(r => r.Product)
            .FirstAsync(r => r.Id == review.Id);

        return _mapper.Map<ReviewDto>(created);
    }

    public async Task<ReviewDto> ApproveReviewAsync(int id)
    {
        var review = await _unitOfWork.Repository<Review>().Query()
            .Include(r => r.User)
            .Include(r => r.Product)
            .FirstOrDefaultAsync(r => r.Id == id)
            ?? throw new NotFoundException(nameof(Review), id);

        review.IsApproved = true;
        await _unitOfWork.Repository<Review>().UpdateAsync(review);
        await _unitOfWork.SaveChangesAsync();

        return _mapper.Map<ReviewDto>(review);
    }

    public async Task DeleteReviewAsync(int id)
    {
        var review = await _unitOfWork.Repository<Review>().GetByIdAsync(id)
            ?? throw new NotFoundException(nameof(Review), id);

        await _unitOfWork.Repository<Review>().DeleteAsync(review);
        await _unitOfWork.SaveChangesAsync();
    }
}

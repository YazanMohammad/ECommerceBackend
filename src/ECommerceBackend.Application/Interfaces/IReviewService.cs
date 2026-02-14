using ECommerceBackend.Application.Common;
using ECommerceBackend.Application.DTOs.Reviews;

namespace ECommerceBackend.Application.Interfaces;

public interface IReviewService
{
    Task<PagedResult<ReviewDto>> GetProductReviewsAsync(int productId, QueryParameters parameters);
    Task<PagedResult<ReviewDto>> GetAllReviewsAsync(QueryParameters parameters, bool? isApproved = null);
    Task<ReviewDto> CreateReviewAsync(CreateReviewDto dto, string userId);
    Task<ReviewDto> ApproveReviewAsync(int id);
    Task DeleteReviewAsync(int id);
}

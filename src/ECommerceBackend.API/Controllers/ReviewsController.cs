using System.Security.Claims;
using ECommerceBackend.Application.Common;
using ECommerceBackend.Application.DTOs.Reviews;
using ECommerceBackend.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceBackend.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ReviewsController : ControllerBase
{
    private readonly IReviewService _reviewService;

    public ReviewsController(IReviewService reviewService) => _reviewService = reviewService;

    [HttpGet("product/{productId:int}")]
    public async Task<ActionResult<ApiResponse<PagedResult<ReviewDto>>>> GetProductReviews(
        int productId, [FromQuery] QueryParameters parameters)
    {
        var result = await _reviewService.GetProductReviewsAsync(productId, parameters);
        return Ok(ApiResponse<PagedResult<ReviewDto>>.SuccessResponse(result));
    }

    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<ReviewDto>>>> GetAllReviews(
        [FromQuery] QueryParameters parameters, [FromQuery] bool? isApproved)
    {
        var result = await _reviewService.GetAllReviewsAsync(parameters, isApproved);
        return Ok(ApiResponse<PagedResult<ReviewDto>>.SuccessResponse(result));
    }

    [Authorize]
    [HttpPost]
    public async Task<ActionResult<ApiResponse<ReviewDto>>> CreateReview(CreateReviewDto dto)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value!;
        var result = await _reviewService.CreateReviewAsync(dto, userId);
        return Ok(ApiResponse<ReviewDto>.SuccessResponse(result, "Review submitted for approval."));
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("approve/{id:int}")]
    public async Task<ActionResult<ApiResponse<ReviewDto>>> ApproveReview(int id)
    {
        var result = await _reviewService.ApproveReviewAsync(id);
        return Ok(ApiResponse<ReviewDto>.SuccessResponse(result, "Review approved."));
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:int}")]
    public async Task<ActionResult<ApiResponse<string>>> DeleteReview(int id)
    {
        await _reviewService.DeleteReviewAsync(id);
        return Ok(ApiResponse<string>.SuccessResponse("Review deleted."));
    }
}

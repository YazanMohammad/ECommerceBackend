using System.Security.Claims;
using ECommerceBackend.Application.Common;
using ECommerceBackend.Application.DTOs.Cart;
using ECommerceBackend.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceBackend.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class CartController : ControllerBase
{
    private readonly ICartService _cartService;

    public CartController(ICartService cartService) => _cartService = cartService;

    private string UserId => User.FindFirst(ClaimTypes.NameIdentifier)?.Value!;

    [HttpGet]
    public async Task<ActionResult<ApiResponse<CartDto>>> GetCart()
    {
        var result = await _cartService.GetCartAsync(UserId);
        return Ok(ApiResponse<CartDto>.SuccessResponse(result));
    }

    [HttpPost("add-item")]
    public async Task<ActionResult<ApiResponse<CartDto>>> AddToCart(AddToCartDto dto)
    {
        var result = await _cartService.AddToCartAsync(UserId, dto);
        return Ok(ApiResponse<CartDto>.SuccessResponse(result, "Item added to cart."));
    }

    [HttpPut("update-item/{cartItemId:int}")]
    public async Task<ActionResult<ApiResponse<CartDto>>> UpdateCartItem(int cartItemId, UpdateCartItemDto dto)
    {
        var result = await _cartService.UpdateCartItemAsync(UserId, cartItemId, dto);
        return Ok(ApiResponse<CartDto>.SuccessResponse(result, "Cart updated."));
    }

    [HttpDelete("remove-item/{cartItemId:int}")]
    public async Task<ActionResult<ApiResponse<CartDto>>> RemoveFromCart(int cartItemId)
    {
        var result = await _cartService.RemoveFromCartAsync(UserId, cartItemId);
        return Ok(ApiResponse<CartDto>.SuccessResponse(result, "Item removed from cart."));
    }

    [HttpDelete("clear")]
    public async Task<ActionResult<ApiResponse<string>>> ClearCart()
    {
        await _cartService.ClearCartAsync(UserId);
        return Ok(ApiResponse<string>.SuccessResponse("Cart cleared."));
    }
}

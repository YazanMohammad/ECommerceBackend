using ECommerceBackend.Application.Common;
using ECommerceBackend.Application.DTOs.Users;
using ECommerceBackend.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceBackend.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService) => _userService = userService;

    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<UserDto>>>> GetUsers(
        [FromQuery] QueryParameters parameters)
    {
        var result = await _userService.GetUsersAsync(parameters);
        return Ok(ApiResponse<PagedResult<UserDto>>.SuccessResponse(result));
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ApiResponse<UserDto>>> GetUser(string id)
    {
        var result = await _userService.GetUserByIdAsync(id);
        if (result == null) return NotFound(ApiResponse<UserDto>.FailResponse("User not found."));
        return Ok(ApiResponse<UserDto>.SuccessResponse(result));
    }

    [HttpPut("{id}/status")]
    public async Task<ActionResult<ApiResponse<string>>> UpdateStatus(string id, UpdateUserStatusDto dto)
    {
        await _userService.UpdateUserStatusAsync(id, dto);
        return Ok(ApiResponse<string>.SuccessResponse("User status updated."));
    }

    [HttpPut("{id}/role")]
    public async Task<ActionResult<ApiResponse<string>>> UpdateRole(string id, UpdateUserRoleDto dto)
    {
        await _userService.UpdateUserRoleAsync(id, dto);
        return Ok(ApiResponse<string>.SuccessResponse("User role updated."));
    }
}

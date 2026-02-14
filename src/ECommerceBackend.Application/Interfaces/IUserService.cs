using ECommerceBackend.Application.Common;
using ECommerceBackend.Application.DTOs.Users;

namespace ECommerceBackend.Application.Interfaces;

public interface IUserService
{
    Task<PagedResult<UserDto>> GetUsersAsync(QueryParameters parameters);
    Task<UserDto?> GetUserByIdAsync(string id);
    Task UpdateUserStatusAsync(string id, UpdateUserStatusDto dto);
    Task UpdateUserRoleAsync(string id, UpdateUserRoleDto dto);
}

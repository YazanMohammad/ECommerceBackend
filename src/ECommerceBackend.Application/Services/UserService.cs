using ECommerceBackend.Application.Common;
using ECommerceBackend.Application.DTOs.Users;
using ECommerceBackend.Application.Interfaces;
using ECommerceBackend.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ECommerceBackend.Application.Services;

public class UserService : IUserService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;

    public UserService(UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager)
    {
        _userManager = userManager;
        _roleManager = roleManager;
    }

    public async Task<PagedResult<UserDto>> GetUsersAsync(QueryParameters parameters)
    {
        var query = _userManager.Users.AsQueryable();

        if (!string.IsNullOrWhiteSpace(parameters.Search))
            query = query.Where(u =>
                u.Email!.Contains(parameters.Search) ||
                u.FirstName.Contains(parameters.Search) ||
                u.LastName.Contains(parameters.Search));

        var totalCount = await query.CountAsync();
        var users = await query
            .OrderByDescending(u => u.CreatedAt)
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync();

        var userDtos = new List<UserDto>();
        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            userDtos.Add(new UserDto
            {
                Id = user.Id,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email!,
                IsActive = user.IsActive,
                CreatedAt = user.CreatedAt,
                LastLoginAt = user.LastLoginAt,
                Roles = roles.ToList()
            });
        }

        return new PagedResult<UserDto>
        {
            Items = userDtos,
            TotalCount = totalCount,
            Page = parameters.Page,
            PageSize = parameters.PageSize
        };
    }

    public async Task<UserDto?> GetUserByIdAsync(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return null;

        var roles = await _userManager.GetRolesAsync(user);
        return new UserDto
        {
            Id = user.Id,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email!,
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt,
            LastLoginAt = user.LastLoginAt,
            Roles = roles.ToList()
        };
    }

    public async Task UpdateUserStatusAsync(string id, UpdateUserStatusDto dto)
    {
        var user = await _userManager.FindByIdAsync(id)
            ?? throw new NotFoundException(nameof(ApplicationUser), id);

        user.IsActive = dto.IsActive;
        if (!dto.IsActive)
        {
            user.RefreshToken = null;
            user.RefreshTokenExpiryTime = null;
            EnsureSucceeded(await _userManager.UpdateSecurityStampAsync(user));
        }
        else
        {
            EnsureSucceeded(await _userManager.UpdateAsync(user));
        }
    }

    public async Task UpdateUserRoleAsync(string id, UpdateUserRoleDto dto)
    {
        var user = await _userManager.FindByIdAsync(id)
            ?? throw new NotFoundException(nameof(ApplicationUser), id);

        var role = new[] { "Admin", "Customer" }.FirstOrDefault(knownRole =>
            string.Equals(knownRole, dto.Role, StringComparison.OrdinalIgnoreCase));
        if (role == null || !await _roleManager.RoleExistsAsync(role))
            throw new ArgumentException("A known, existing role is required.", nameof(dto));

        var currentRoles = await _userManager.GetRolesAsync(user);
        EnsureSucceeded(await _userManager.RemoveFromRolesAsync(user, currentRoles));
        EnsureSucceeded(await _userManager.AddToRoleAsync(user, role));
        user.RefreshToken = null;
        user.RefreshTokenExpiryTime = null;
        EnsureSucceeded(await _userManager.UpdateSecurityStampAsync(user));
    }

    private static void EnsureSucceeded(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException("Unable to update user security settings.");
    }
}

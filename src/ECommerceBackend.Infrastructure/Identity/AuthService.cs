using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;
using ECommerceBackend.Application.DTOs.Auth;
using ECommerceBackend.Application.Interfaces;
using ECommerceBackend.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;

namespace ECommerceBackend.Infrastructure.Identity;

public class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly JwtTokenGenerator _jwtTokenGenerator;
    private readonly IConfiguration _configuration;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        JwtTokenGenerator jwtTokenGenerator,
        IConfiguration configuration)
    {
        _userManager = userManager;
        _jwtTokenGenerator = jwtTokenGenerator;
        _configuration = configuration;
    }

    public async Task<AuthResponseDto> RegisterAsync(RegisterDto dto)
    {
        var existingUser = await _userManager.FindByEmailAsync(dto.Email);
        if (existingUser != null)
            throw new InvalidOperationException("A user with this email already exists.");

        var user = new ApplicationUser
        {
            UserName = dto.Email,
            Email = dto.Email,
            FirstName = dto.FirstName,
            LastName = dto.LastName
        };

        var result = await _userManager.CreateAsync(user, dto.Password);
        if (!result.Succeeded)
            throw new InvalidOperationException(
                string.Join("; ", result.Errors.Select(e => e.Description)));

        EnsureSucceeded(await _userManager.AddToRoleAsync(user, "Customer"));

        return await GenerateAuthResponse(user);
    }

    public async Task<AuthResponseDto> LoginAsync(LoginDto dto)
    {
        var user = await _userManager.FindByEmailAsync(dto.Email);
        if (user == null || !user.IsActive || await _userManager.IsLockedOutAsync(user))
            throw new UnauthorizedAccessException("Invalid email or password.");

        if (!await _userManager.CheckPasswordAsync(user, dto.Password))
        {
            EnsureSucceeded(await _userManager.AccessFailedAsync(user));
            throw new UnauthorizedAccessException("Invalid email or password.");
        }

        EnsureSucceeded(await _userManager.ResetAccessFailedCountAsync(user));
        user.LastLoginAt = DateTime.UtcNow;
        EnsureSucceeded(await _userManager.UpdateAsync(user));

        return await GenerateAuthResponse(user);
    }

    public async Task<AuthResponseDto> RefreshTokenAsync(RefreshTokenDto dto)
    {
        ClaimsPrincipal? principal;
        try
        {
            principal = _jwtTokenGenerator.GetPrincipalFromExpiredToken(dto.AccessToken);
        }
        catch (Exception exception) when (exception is SecurityTokenException or ArgumentException)
        {
            // Do not propagate token-bearing validation details into responses or application logs.
            throw new UnauthorizedAccessException("Invalid access token.");
        }
        if (principal == null)
            throw new UnauthorizedAccessException("Invalid access token.");

        var userId = principal.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (userId == null)
            throw new UnauthorizedAccessException("Invalid access token.");

        var user = await _userManager.FindByIdAsync(userId);
        var stamp = principal.FindFirstValue(JwtTokenGenerator.SecurityStampClaimType);
        if (user == null || !user.IsActive ||
            string.IsNullOrWhiteSpace(stamp) ||
            !string.Equals(user.SecurityStamp, stamp, StringComparison.Ordinal) ||
            string.IsNullOrWhiteSpace(dto.RefreshToken) ||
            string.IsNullOrWhiteSpace(user.RefreshToken) ||
            user.RefreshToken != dto.RefreshToken ||
            user.RefreshTokenExpiryTime is not { } expiry || expiry <= DateTime.UtcNow)
        {
            throw new UnauthorizedAccessException("Invalid or expired refresh token.");
        }

        var currentRoles = await _userManager.GetRolesAsync(user);
        if (!currentRoles.ToHashSet(StringComparer.Ordinal)
            .SetEquals(principal.FindAll(ClaimTypes.Role).Select(claim => claim.Value)))
            throw new UnauthorizedAccessException("Invalid or expired refresh token.");

        return await GenerateAuthResponse(user);
    }

    public async Task RevokeTokenAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null) throw new KeyNotFoundException("User not found.");

        user.RefreshToken = null;
        user.RefreshTokenExpiryTime = null;
        EnsureSucceeded(await _userManager.UpdateSecurityStampAsync(user));
    }

    private static void EnsureSucceeded(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException("Unable to update authentication state.");
    }

    private async Task<AuthResponseDto> GenerateAuthResponse(ApplicationUser user)
    {
        var roles = await _userManager.GetRolesAsync(user);
        var accessToken = _jwtTokenGenerator.GenerateAccessToken(user, roles);
        var refreshToken = _jwtTokenGenerator.GenerateRefreshToken();

        var refreshTokenDays = int.Parse(
            _configuration["JwtSettings:RefreshTokenExpirationDays"] ?? "7");

        // Existing single-session storage is plaintext: database/backups must be protected as credentials.
        // Hashing and its rollout are a separate change, intentionally not introduced here.
        user.RefreshToken = refreshToken;
        user.RefreshTokenExpiryTime = DateTime.UtcNow.AddDays(refreshTokenDays);
        EnsureSucceeded(await _userManager.UpdateAsync(user));

        return new AuthResponseDto
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresAt = DateTime.UtcNow.AddMinutes(
                int.Parse(_configuration["JwtSettings:AccessTokenExpirationMinutes"] ?? "15")),
            Email = user.Email!,
            FullName = $"{user.FirstName} {user.LastName}",
            Roles = roles.ToList()
        };
    }
}

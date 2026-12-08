using System.Security.Claims;
using System.Text;
using ECommerceBackend.Application.Interfaces;
using ECommerceBackend.Domain.Entities;
using ECommerceBackend.Domain.Interfaces;
using ECommerceBackend.Infrastructure.Caching;
using ECommerceBackend.Infrastructure.Data;
using ECommerceBackend.Infrastructure.Identity;
using ECommerceBackend.Infrastructure.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace ECommerceBackend.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // Database
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(PostgresConnection.FromUri(configuration["DATABASE_URL"])));

        // Identity
        services.AddIdentity<ApplicationUser, IdentityRole>(options =>
            {
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Password.RequiredLength = 8;
                options.User.RequireUniqueEmail = true;
            })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

        services.AddJwtAuthentication(configuration);

        // Authorization
        services.AddAuthorizationBuilder()
            .AddPolicy("RequireAdmin", policy => policy.RequireRole("Admin"))
            .AddPolicy("RequireCustomer", policy => policy.RequireRole("Customer"));

        // Repositories
        services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // Services
        services.AddScoped<JwtTokenGenerator>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ICacheService, CacheService>();

        // Caching (in-memory, swap to Redis later)
        services.AddDistributedMemoryCache();

        return services;
    }

    // Also usable with isolated Identity stores without configuring a database provider.
    public static IServiceCollection AddJwtAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        // JWT Authentication
        services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    ValidIssuer = configuration["JwtSettings:Issuer"],
                    ValidAudience = configuration["JwtSettings:Audience"],
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(configuration["JwtSettings:Key"]!)),
                    ClockSkew = TimeSpan.Zero
                };
                options.Events = new JwtBearerEvents
                {
                    // Resolve Identity only after cryptographic validation. Anonymous requests stay database-free.
                    OnTokenValidated = async context =>
                    {
                        var userId = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                        var stamp = context.Principal?.FindFirstValue(JwtTokenGenerator.SecurityStampClaimType);
                        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(stamp))
                        {
                            context.Fail("Invalid authentication token.");
                            return;
                        }

                        var users = context.HttpContext.RequestServices.GetRequiredService<UserManager<ApplicationUser>>();
                        var user = await users.FindByIdAsync(userId);
                        if (user == null || !user.IsActive ||
                            !string.Equals(user.SecurityStamp, stamp, StringComparison.Ordinal))
                        {
                            context.Fail("Invalid authentication token.");
                            return;
                        }

                        var currentRoles = await users.GetRolesAsync(user);
                        var tokenRoles = context.Principal!.FindAll(ClaimTypes.Role).Select(claim => claim.Value);
                        if (!currentRoles.ToHashSet(StringComparer.Ordinal).SetEquals(tokenRoles))
                            context.Fail("Invalid authentication token.");
                    }
                };
            });

        return services;
    }
}

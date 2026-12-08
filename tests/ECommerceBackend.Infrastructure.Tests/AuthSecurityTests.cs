using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using ECommerceBackend.Application.DTOs.Auth;
using ECommerceBackend.Application.DTOs.Users;
using ECommerceBackend.Application.Services;
using ECommerceBackend.Domain.Entities;
using ECommerceBackend.Infrastructure;
using ECommerceBackend.Infrastructure.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using ECommerceBackend.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ECommerceBackend.Infrastructure.Tests;

public class AuthSecurityTests
{
    [Theory]
    [InlineData("inactive")]
    [InlineData("missing-expiry")]
    [InlineData("missing-token")]
    [InlineData("expired")]
    [InlineData("wrong-token")]
    public async Task Refresh_rejects_invalid_session(string scenario)
    {
        await using var fixture = new IdentityFixture();
        var user = await fixture.CreateUserAsync();
        user.IsActive = scenario != "inactive";
        user.RefreshToken = scenario == "missing-token" ? null : "synthetic-refresh";
        user.RefreshTokenExpiryTime = scenario == "missing-expiry" ? null
            : scenario == "expired" ? DateTime.UtcNow.AddMinutes(-1) : DateTime.UtcNow.AddDays(1);
        Assert.True((await fixture.Users.UpdateAsync(user)).Succeeded);
        var token = fixture.Tokens.GenerateAccessToken(user, ["Customer"]);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => fixture.Auth.RefreshTokenAsync(new RefreshTokenDto
        {
            AccessToken = token,
            RefreshToken = scenario == "missing-token" ? null! : scenario == "wrong-token" ? "wrong" : "synthetic-refresh"
        }));
    }

    [Fact]
    public async Task Deactivation_revokes_refresh_and_rotates_security_stamp()
    {
        await using var fixture = new IdentityFixture();
        var user = await fixture.CreateUserAsync();
        var login = await fixture.Auth.LoginAsync(new LoginDto { Email = user.Email!, Password = IdentityFixture.Password });
        var oldStamp = user.SecurityStamp;

        await fixture.UserService.UpdateUserStatusAsync(user.Id, new UpdateUserStatusDto { IsActive = false });
        fixture.Services.GetRequiredService<ApplicationDbContext>().ChangeTracker.Clear();
        var stored = await fixture.Users.FindByIdAsync(user.Id);
        Assert.NotNull(stored);
        Assert.False(stored.IsActive);
        Assert.Null(stored.RefreshToken);
        Assert.Null(stored.RefreshTokenExpiryTime);
        Assert.NotEqual(oldStamp, stored.SecurityStamp);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => fixture.Auth.RefreshTokenAsync(new RefreshTokenDto
        { AccessToken = login.AccessToken, RefreshToken = login.RefreshToken }));
    }

    [Theory]
    [InlineData("unknown")]
    [InlineData("missing-known")]
    [InlineData("custom-existing")]
    public async Task Invalid_role_change_preserves_current_membership_and_session(string scenario)
    {
        await using var fixture = new IdentityFixture();
        var user = await fixture.CreateUserAsync();
        var login = await fixture.Auth.LoginAsync(new LoginDto { Email = user.Email!, Password = IdentityFixture.Password });
        var oldStamp = user.SecurityStamp;
        var requestedRole = "Unknown";
        if (scenario == "missing-known")
        {
            Assert.True((await fixture.Roles.DeleteAsync((await fixture.Roles.FindByNameAsync("Admin"))!)).Succeeded);
            requestedRole = "Admin";
        }
        if (scenario == "custom-existing")
        {
            Assert.True((await fixture.Roles.CreateAsync(new IdentityRole("Superuser"))).Succeeded);
            requestedRole = "Superuser";
        }

        await Assert.ThrowsAsync<ArgumentException>(() => fixture.UserService.UpdateUserRoleAsync(user.Id,
            new UpdateUserRoleDto { Role = requestedRole }));
        fixture.Services.GetRequiredService<ApplicationDbContext>().ChangeTracker.Clear();
        var stored = (await fixture.Users.FindByIdAsync(user.Id))!;
        Assert.Equal(new[] { "Customer" }, await fixture.Users.GetRolesAsync(stored));
        Assert.Equal(oldStamp, stored.SecurityStamp);
        Assert.Equal(login.RefreshToken, stored.RefreshToken);
    }

    [Fact]
    public async Task Role_change_revokes_existing_refresh_session()
    {
        await using var fixture = new IdentityFixture();
        var user = await fixture.CreateUserAsync();
        Assert.True((await fixture.Users.AddToRoleAsync(user, "Admin")).Succeeded);
        var login = await fixture.Auth.LoginAsync(new LoginDto { Email = user.Email!, Password = IdentityFixture.Password });
        var stamp = user.SecurityStamp;

        await fixture.UserService.UpdateUserRoleAsync(user.Id, new UpdateUserRoleDto { Role = "Customer" });
        fixture.Services.GetRequiredService<ApplicationDbContext>().ChangeTracker.Clear();
        var stored = (await fixture.Users.FindByIdAsync(user.Id))!;
        Assert.Equal(new[] { "Customer" }, await fixture.Users.GetRolesAsync(stored));
        Assert.Null(stored.RefreshToken);
        Assert.Null(stored.RefreshTokenExpiryTime);
        Assert.NotEqual(stamp, stored.SecurityStamp);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => fixture.Auth.RefreshTokenAsync(new RefreshTokenDto
        { AccessToken = login.AccessToken, RefreshToken = login.RefreshToken }));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task Failed_role_identity_mutation_cannot_silently_grant_role(int rejectedValidation)
    {
        await using var fixture = new IdentityFixture();
        var user = await fixture.CreateUserAsync();
        fixture.Services.GetRequiredService<ValidationFailure>().RejectOnCall = rejectedValidation;

        await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.UserService.UpdateUserRoleAsync(user.Id,
            new UpdateUserRoleDto { Role = "Admin" }));
        fixture.Services.GetRequiredService<ApplicationDbContext>().ChangeTracker.Clear();
        var stored = (await fixture.Users.FindByIdAsync(user.Id))!;
        Assert.False(await fixture.Users.IsInRoleAsync(stored, "Admin"));
    }

    [Fact]
    public async Task Login_enforces_configured_identity_lockout()
    {
        await using var fixture = new IdentityFixture();
        var user = await fixture.CreateUserAsync();
        for (var attempt = 1; attempt <= 3; attempt++)
        {
            var error = await Assert.ThrowsAsync<UnauthorizedAccessException>(() => fixture.Auth.LoginAsync(
                new LoginDto { Email = user.Email!, Password = "incorrect" }));
            Assert.Equal("Invalid email or password.", error.Message);
            fixture.Services.GetRequiredService<ApplicationDbContext>().ChangeTracker.Clear();
            user = (await fixture.Users.FindByIdAsync(user.Id))!;
            if (attempt < 3)
                Assert.Equal(attempt, user.AccessFailedCount);
        }
        Assert.True(await fixture.Users.IsLockedOutAsync(user));
        var locked = await Assert.ThrowsAsync<UnauthorizedAccessException>(() => fixture.Auth.LoginAsync(
            new LoginDto { Email = user.Email!, Password = IdentityFixture.Password }));
        Assert.Equal("Invalid email or password.", locked.Message);
        Assert.Null(user.RefreshToken);
        Assert.Null(user.LastLoginAt);

        Assert.True((await fixture.Users.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddMinutes(-1))).Succeeded);
        var login = await fixture.Auth.LoginAsync(new LoginDto { Email = user.Email!, Password = IdentityFixture.Password });
        Assert.False(string.IsNullOrWhiteSpace(login.AccessToken));
    }

    [Fact]
    public async Task Successful_login_resets_failure_count_and_rotates_refresh_on_use()
    {
        await using var fixture = new IdentityFixture();
        var user = await fixture.CreateUserAsync();
        Assert.True((await fixture.Users.AccessFailedAsync(user)).Succeeded);
        var login = await fixture.Auth.LoginAsync(new LoginDto { Email = user.Email!, Password = IdentityFixture.Password });
        fixture.Services.GetRequiredService<ApplicationDbContext>().ChangeTracker.Clear();
        var stored = (await fixture.Users.FindByIdAsync(user.Id))!;
        Assert.Equal(0, stored.AccessFailedCount);
        Assert.NotNull(stored.LastLoginAt);
        Assert.Equal(login.RefreshToken, stored.RefreshToken);
        Assert.True(stored.RefreshTokenExpiryTime > DateTime.UtcNow);
        Assert.Equal(new[] { "Customer" }, login.Roles);

        var refreshed = await fixture.Auth.RefreshTokenAsync(new RefreshTokenDto
        { AccessToken = login.AccessToken, RefreshToken = login.RefreshToken });
        Assert.NotEqual(login.RefreshToken, refreshed.RefreshToken);
        Assert.NotEqual(login.AccessToken, refreshed.AccessToken);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => fixture.Auth.RefreshTokenAsync(new RefreshTokenDto
        { AccessToken = login.AccessToken, RefreshToken = login.RefreshToken }));
    }

    [Theory]
    [InlineData("inactive")]
    [InlineData("missing")]
    public async Task Login_failures_do_not_disclose_account_status(string scenario)
    {
        await using var fixture = new IdentityFixture();
        var user = await fixture.CreateUserAsync();
        user.IsActive = false;
        Assert.True((await fixture.Users.UpdateAsync(user)).Succeeded);
        var error = await Assert.ThrowsAsync<UnauthorizedAccessException>(() => fixture.Auth.LoginAsync(new LoginDto
        {
            Email = scenario == "missing" ? "missing@example.invalid" : user.Email!,
            Password = IdentityFixture.Password
        }));
        Assert.Equal("Invalid email or password.", error.Message);
        Assert.Null(user.RefreshToken);
    }

    [Fact]
    public async Task Access_token_binds_to_current_identity_security_stamp()
    {
        await using var fixture = new IdentityFixture();
        var user = await fixture.CreateUserAsync();
        var login = await fixture.Auth.LoginAsync(new LoginDto { Email = user.Email!, Password = IdentityFixture.Password });
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(login.AccessToken);
        Assert.Equal(user.SecurityStamp, jwt.Claims.SingleOrDefault(claim => claim.Type == "security_stamp")?.Value);
        Assert.Equal("HS256", jwt.Header.Alg);
    }

    [Fact]
    public async Task Unchanged_active_user_access_token_authenticates()
    {
        await using var fixture = new IdentityFixture();
        var user = await fixture.CreateUserAsync();
        var login = await fixture.Auth.LoginAsync(new LoginDto { Email = user.Email!, Password = IdentityFixture.Password });
        var authentication = await fixture.AuthenticateAsync(login.AccessToken);
        Assert.True(authentication.Succeeded, authentication.Failure?.Message);
        Assert.True(authentication.Principal!.IsInRole("Customer"));
    }

    [Theory]
    [InlineData("deactivated")]
    [InlineData("inactive-directly")]
    [InlineData("role-change")]
    [InlineData("role-removed-directly")]
    [InlineData("stamp-changed")]
    [InlineData("deleted")]
    public async Task Previously_valid_access_token_is_rejected_after_security_change(string scenario)
    {
        await using var fixture = new IdentityFixture();
        var user = await fixture.CreateUserAsync();
        Assert.True((await fixture.Users.AddToRoleAsync(user, "Admin")).Succeeded);
        var login = await fixture.Auth.LoginAsync(new LoginDto { Email = user.Email!, Password = IdentityFixture.Password });
        Assert.True((await fixture.AuthenticateAsync(login.AccessToken)).Succeeded);

        switch (scenario)
        {
            case "deactivated":
                await fixture.UserService.UpdateUserStatusAsync(user.Id, new UpdateUserStatusDto { IsActive = false });
                break;
            case "inactive-directly":
                user.IsActive = false;
                Assert.True((await fixture.Users.UpdateAsync(user)).Succeeded);
                break;
            case "role-change":
                await fixture.UserService.UpdateUserRoleAsync(user.Id, new UpdateUserRoleDto { Role = "Customer" });
                break;
            case "role-removed-directly":
                Assert.True((await fixture.Users.RemoveFromRoleAsync(user, "Admin")).Succeeded);
                break;
            case "stamp-changed":
                Assert.True((await fixture.Users.UpdateSecurityStampAsync(user)).Succeeded);
                break;
            case "deleted":
                Assert.True((await fixture.Users.DeleteAsync(user)).Succeeded);
                break;
        }
        var authentication = await fixture.AuthenticateAsync(login.AccessToken);
        Assert.False(authentication.Succeeded);
        Assert.NotNull(authentication.Failure);
    }

    [Fact]
    public async Task Bearer_validation_rejects_other_hmac_algorithms_even_with_valid_key()
    {
        await using var fixture = new IdentityFixture();
        var user = await fixture.CreateUserAsync();
        var original = fixture.Tokens.GenerateAccessToken(user, ["Customer"]);
        var claims = new JwtSecurityTokenHandler().ReadJwtToken(original).Claims;
        var token = fixture.SignToken(claims, SecurityAlgorithms.HmacSha384);
        var authentication = await fixture.AuthenticateAsync(token);
        Assert.False(authentication.Succeeded);
        Assert.NotNull(authentication.Failure);
        Assert.ThrowsAny<SecurityTokenException>(() => fixture.Tokens.GetPrincipalFromExpiredToken(token));
    }

    [Fact]
    public async Task Registration_does_not_issue_session_when_customer_assignment_fails()
    {
        await using var fixture = new IdentityFixture();
        Assert.True((await fixture.Roles.CreateAsync(new IdentityRole("Customer"))).Succeeded);
        fixture.Services.GetRequiredService<ValidationFailure>().RejectOnCall = 2;

        await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Auth.RegisterAsync(new RegisterDto
        {
            Email = "new@example.invalid", Password = IdentityFixture.Password,
            FirstName = "Synthetic", LastName = "Customer"
        }));
        fixture.Services.GetRequiredService<ApplicationDbContext>().ChangeTracker.Clear();
        var stored = await fixture.Users.FindByEmailAsync("new@example.invalid");
        Assert.NotNull(stored);
        Assert.Null(stored.RefreshToken);
        Assert.Null(stored.RefreshTokenExpiryTime);
        Assert.Empty(await fixture.Users.GetRolesAsync(stored));
    }

    [Theory]
    [InlineData("login", 1)]
    [InlineData("login", 2)]
    [InlineData("refresh", 1)]
    [InlineData("revoke", 1)]
    public async Task Failed_session_persistence_is_not_reported_as_success(string operation, int rejectedValidation)
    {
        await using var fixture = new IdentityFixture();
        var user = await fixture.CreateUserAsync();
        AuthResponseDto? previous = null;
        if (operation != "login")
            previous = await fixture.Auth.LoginAsync(new LoginDto { Email = user.Email!, Password = IdentityFixture.Password });
        fixture.Services.GetRequiredService<ValidationFailure>().RejectOnCall = rejectedValidation;

        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
        {
            if (operation == "login")
                await fixture.Auth.LoginAsync(new LoginDto { Email = user.Email!, Password = IdentityFixture.Password });
            else if (operation == "refresh")
                await fixture.Auth.RefreshTokenAsync(new RefreshTokenDto
                { AccessToken = previous!.AccessToken, RefreshToken = previous.RefreshToken });
            else
                await fixture.Auth.RevokeTokenAsync(user.Id);
        });
        fixture.Services.GetRequiredService<ApplicationDbContext>().ChangeTracker.Clear();
        var stored = (await fixture.Users.FindByIdAsync(user.Id))!;
        Assert.Equal(previous?.RefreshToken, stored.RefreshToken);
    }

    [Fact]
    public async Task Explicit_revocation_invalidates_access_and_refresh_tokens()
    {
        await using var fixture = new IdentityFixture();
        var user = await fixture.CreateUserAsync();
        var login = await fixture.Auth.LoginAsync(new LoginDto { Email = user.Email!, Password = IdentityFixture.Password });
        Assert.True((await fixture.AuthenticateAsync(login.AccessToken)).Succeeded);

        await fixture.Auth.RevokeTokenAsync(user.Id);
        Assert.False((await fixture.AuthenticateAsync(login.AccessToken)).Succeeded);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => fixture.Auth.RefreshTokenAsync(new RefreshTokenDto
        { AccessToken = login.AccessToken, RefreshToken = login.RefreshToken }));
        fixture.Services.GetRequiredService<ApplicationDbContext>().ChangeTracker.Clear();
        var stored = (await fixture.Users.FindByIdAsync(user.Id))!;
        Assert.Null(stored.RefreshToken);
        Assert.Null(stored.RefreshTokenExpiryTime);
    }

    [Theory]
    [InlineData("malformed")]
    [InlineData("empty")]
    [InlineData("tampered")]
    [InlineData("other-algorithm")]
    public async Task Refresh_returns_generic_unauthorized_for_invalid_access_token(string scenario)
    {
        await using var fixture = new IdentityFixture();
        var user = await fixture.CreateUserAsync();
        var login = await fixture.Auth.LoginAsync(new LoginDto { Email = user.Email!, Password = IdentityFixture.Password });
        var accessToken = scenario switch
        {
            "empty" => "",
            "tampered" => login.AccessToken[..^12] + "invalidchars",
            "other-algorithm" => fixture.SignToken(new JwtSecurityTokenHandler().ReadJwtToken(login.AccessToken).Claims,
                SecurityAlgorithms.HmacSha384),
            _ => "not-a-token"
        };
        var error = await Assert.ThrowsAsync<UnauthorizedAccessException>(() => fixture.Auth.RefreshTokenAsync(new RefreshTokenDto
        { AccessToken = accessToken, RefreshToken = login.RefreshToken }));
        Assert.Equal("Invalid access token.", error.Message);
    }

    [Theory]
    [InlineData("stamp-changed")]
    [InlineData("missing-stamp")]
    [InlineData("roles-changed")]
    public async Task Refresh_rejects_revoked_identity_snapshot(string scenario)
    {
        await using var fixture = new IdentityFixture();
        var user = await fixture.CreateUserAsync();
        var login = await fixture.Auth.LoginAsync(new LoginDto { Email = user.Email!, Password = IdentityFixture.Password });
        var token = login.AccessToken;
        if (scenario == "stamp-changed")
            Assert.True((await fixture.Users.UpdateSecurityStampAsync(user)).Succeeded);
        else if (scenario == "roles-changed")
            Assert.True((await fixture.Users.RemoveFromRoleAsync(user, "Customer")).Succeeded);
        else
            token = fixture.SignToken(new JwtSecurityTokenHandler().ReadJwtToken(token).Claims
                .Where(claim => claim.Type != "security_stamp"));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => fixture.Auth.RefreshTokenAsync(new RefreshTokenDto
        { AccessToken = token, RefreshToken = login.RefreshToken }));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("not-a-valid-jwt")]
    public async Task Anonymous_or_invalid_bearer_never_resolves_identity_store(string? token)
    {
        // No UserManager or DbContext is registered: any identity access would fail this test.
        await using var fixture = new IdentityFixture();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddJwtAuthentication(fixture.Services.GetRequiredService<IConfiguration>());
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        if (token != null)
            context.Request.Headers.Authorization = "Bearer " + token;

        var authentication = await context.AuthenticateAsync(JwtBearerDefaults.AuthenticationScheme);
        Assert.False(authentication.Succeeded);
        Assert.Equal(token == null, authentication.None);
    }

    [Fact]
    public async Task Expired_access_token_can_refresh_when_identity_and_refresh_token_are_current()
    {
        await using var fixture = new IdentityFixture();
        var user = await fixture.CreateUserAsync();
        var login = await fixture.Auth.LoginAsync(new LoginDto { Email = user.Email!, Password = IdentityFixture.Password });
        var expiredToken = fixture.SignToken(new JwtSecurityTokenHandler().ReadJwtToken(login.AccessToken).Claims,
            expires: DateTime.UtcNow.AddMinutes(-1));
        Assert.False((await fixture.AuthenticateAsync(expiredToken)).Succeeded);

        var refreshed = await fixture.Auth.RefreshTokenAsync(new RefreshTokenDto
        { AccessToken = expiredToken, RefreshToken = login.RefreshToken });
        Assert.True((await fixture.AuthenticateAsync(refreshed.AccessToken)).Succeeded);
        Assert.NotEqual(login.RefreshToken, refreshed.RefreshToken);
    }

    [Fact]
    public async Task Legacy_access_token_without_security_stamp_is_rejected()
    {
        await using var fixture = new IdentityFixture();
        var user = await fixture.CreateUserAsync();
        var accessToken = fixture.Tokens.GenerateAccessToken(user, ["Customer"]);
        var legacyToken = fixture.SignToken(new JwtSecurityTokenHandler().ReadJwtToken(accessToken).Claims
            .Where(claim => claim.Type != "security_stamp"));
        Assert.False((await fixture.AuthenticateAsync(legacyToken)).Succeeded);
    }

    [Fact]
    public async Task Customer_registration_issues_only_customer_session()
    {
        await using var fixture = new IdentityFixture();
        Assert.True((await fixture.Roles.CreateAsync(new IdentityRole("Customer"))).Succeeded);
        var response = await fixture.Auth.RegisterAsync(new RegisterDto
        {
            Email = "new@example.invalid", Password = IdentityFixture.Password,
            FirstName = "Synthetic", LastName = "Customer"
        });
        Assert.Equal(new[] { "Customer" }, response.Roles);
        Assert.True((await fixture.AuthenticateAsync(response.AccessToken)).Succeeded);
    }

    [Fact]
    public async Task Reactivation_does_not_restore_revoked_session()
    {
        await using var fixture = new IdentityFixture();
        var user = await fixture.CreateUserAsync();
        var login = await fixture.Auth.LoginAsync(new LoginDto { Email = user.Email!, Password = IdentityFixture.Password });
        await fixture.UserService.UpdateUserStatusAsync(user.Id, new UpdateUserStatusDto { IsActive = false });
        await fixture.UserService.UpdateUserStatusAsync(user.Id, new UpdateUserStatusDto { IsActive = true });

        Assert.False((await fixture.AuthenticateAsync(login.AccessToken)).Succeeded);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => fixture.Auth.RefreshTokenAsync(new RefreshTokenDto
        { AccessToken = login.AccessToken, RefreshToken = login.RefreshToken }));
        var newLogin = await fixture.Auth.LoginAsync(new LoginDto { Email = user.Email!, Password = IdentityFixture.Password });
        Assert.True((await fixture.AuthenticateAsync(newLogin.AccessToken)).Succeeded);
    }

    private sealed class ValidationFailure : IUserValidator<ApplicationUser>
    {
        public int? RejectOnCall { get; set; }
        private int _calls;
        public Task<IdentityResult> ValidateAsync(UserManager<ApplicationUser> manager, ApplicationUser user)
        {
            if (RejectOnCall == null)
                return Task.FromResult(IdentityResult.Success);
            return Task.FromResult(++_calls == RejectOnCall
                ? IdentityResult.Failed(new IdentityError { Code = "SyntheticFailure", Description = "Offline mutation failure." })
                : IdentityResult.Success);
        }
    }

    private sealed class IdentityFixture : IAsyncDisposable
    {
        private readonly ServiceProvider _provider;
        private readonly AsyncServiceScope _scope;
        public UserManager<ApplicationUser> Users => Services.GetRequiredService<UserManager<ApplicationUser>>();
        public RoleManager<IdentityRole> Roles => Services.GetRequiredService<RoleManager<IdentityRole>>();
        public JwtTokenGenerator Tokens => Services.GetRequiredService<JwtTokenGenerator>();
        public AuthService Auth => Services.GetRequiredService<AuthService>();
        public UserService UserService => ActivatorUtilities.CreateInstance<UserService>(Services);
        public IServiceProvider Services => _scope.ServiceProvider;
        public const string Password = "Synthetic-Pass1!";

        public IdentityFixture()
        {
            var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["JwtSettings:Key"] = "offline-synthetic-test-signing-key-at-least-64-bytes-no-real-secrets!",
                ["JwtSettings:Issuer"] = "offline-auth-tests",
                ["JwtSettings:Audience"] = "offline-auth-tests-client",
                ["JwtSettings:AccessTokenExpirationMinutes"] = "15",
                ["JwtSettings:RefreshTokenExpirationDays"] = "7"
            }).Build();
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton<IConfiguration>(config);
            var databaseName = Guid.NewGuid().ToString();
            services.AddDbContext<ApplicationDbContext>(options => options.UseInMemoryDatabase(databaseName));
            services.AddIdentityCore<ApplicationUser>(options =>
                {
                    options.User.RequireUniqueEmail = true;
                    options.Lockout.MaxFailedAccessAttempts = 3;
                    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
                })
                .AddRoles<IdentityRole>()
                .AddEntityFrameworkStores<ApplicationDbContext>();
            services.AddJwtAuthentication(config);
            services.AddSingleton<ValidationFailure>();
            services.AddScoped<IUserValidator<ApplicationUser>>(provider => provider.GetRequiredService<ValidationFailure>());
            services.AddScoped<JwtTokenGenerator>();
            services.AddScoped<AuthService>();
            _provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
            _scope = _provider.CreateAsyncScope();
        }

        public async Task<ApplicationUser> CreateUserAsync()
        {
            foreach (var role in new[] { "Customer", "Admin" })
                if (!await Roles.RoleExistsAsync(role))
                    Assert.True((await Roles.CreateAsync(new IdentityRole(role))).Succeeded);
            var user = new ApplicationUser { UserName = "synthetic@example.invalid", Email = "synthetic@example.invalid" };
            Assert.True((await Users.CreateAsync(user, Password)).Succeeded);
            Assert.True((await Users.AddToRoleAsync(user, "Customer")).Succeeded);
            return user;
        }

        public string SignToken(IEnumerable<Claim> claims, string algorithm = SecurityAlgorithms.HmacSha256, DateTime? expires = null)
        {
            var config = Services.GetRequiredService<IConfiguration>();
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["JwtSettings:Key"]!));
            var token = new JwtSecurityToken(
                issuer: config["JwtSettings:Issuer"],
                audience: config["JwtSettings:Audience"],
                claims: claims.Where(claim => claim.Type is not ("iss" or "aud" or "exp" or "nbf" or "iat")),
                expires: expires ?? DateTime.UtcNow.AddMinutes(15),
                signingCredentials: new SigningCredentials(key, algorithm));
            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        public async Task<AuthenticateResult> AuthenticateAsync(string? token)
        {
            await using var requestScope = _provider.CreateAsyncScope();
            var context = new DefaultHttpContext { RequestServices = requestScope.ServiceProvider };
            if (token != null)
                context.Request.Headers.Authorization = "Bearer " + token;
            return await context.AuthenticateAsync(JwtBearerDefaults.AuthenticationScheme);
        }

        public async ValueTask DisposeAsync()
        {
            await _scope.DisposeAsync();
            await _provider.DisposeAsync();
        }
    }
}

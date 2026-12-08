using ECommerceBackend.Domain.Entities;
using ECommerceBackend.Infrastructure.Data;
using ECommerceBackend.Infrastructure.Data.Seeds;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using System.Data.Common;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ECommerceBackend.Infrastructure.Tests;

public class SeedSafetyTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-an-email")]
    [InlineData("Display Name <admin@example.invalid>")]
    public async Task Invalid_bootstrap_email_is_rejected_before_resolving_database(string? email)
    {
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(Configuration(email, SeedFixture.Password));
        // Deliberately no context or Identity registration: validation must run first.
        await using var provider = services.BuildServiceProvider();
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => DataSeeder.SeedAsync(provider));
        Assert.Contains("BootstrapAdmin:Email", error.Message);
        Assert.DoesNotContain(SeedFixture.Password, error.Message);
    }

    [Fact]
    public async Task Existing_non_admin_email_is_rejected_before_any_seed_writes()
    {
        await using var fixture = new SeedFixture();
        var user = new ApplicationUser { UserName = SeedFixture.Email, Email = SeedFixture.Email };
        Assert.True((await fixture.Users.CreateAsync(user, SeedFixture.Password)).Succeeded);
        var hash = user.PasswordHash;

        var error = await Assert.ThrowsAsync<InvalidOperationException>(fixture.SeedAsync);
        Assert.DoesNotContain(SeedFixture.Email, error.Message);
        fixture.Context.ChangeTracker.Clear();
        Assert.Empty(await fixture.Context.Roles.ToListAsync());
        Assert.Empty(await fixture.Context.Categories.ToListAsync());
        Assert.Empty(await fixture.Context.SiteSettings.ToListAsync());
        var stored = (await fixture.Users.FindByEmailAsync(SeedFixture.Email))!;
        Assert.Equal(hash, stored.PasswordHash);
        Assert.Empty(await fixture.Users.GetRolesAsync(stored));
    }

    [Theory]
    [InlineData("Admin")]
    [InlineData("Customer")]
    public async Task Failed_role_creation_aborts_before_admin_or_catalog_and_hides_identity_details(string rejectedRole)
    {
        await using var fixture = new SeedFixture();
        fixture.Services.GetRequiredService<IdentityFailure>().RejectedRole = rejectedRole;
        var error = await Assert.ThrowsAsync<InvalidOperationException>(fixture.SeedAsync);
        Assert.Contains("role creation failed", error.Message);
        Assert.DoesNotContain(SeedFixture.Email, error.ToString());
        Assert.DoesNotContain(SeedFixture.Password, error.ToString());
        fixture.Context.ChangeTracker.Clear();
        Assert.Empty(await fixture.Context.Users.ToListAsync());
        Assert.Empty(await fixture.Context.SiteSettings.ToListAsync());
    }

    [Theory]
    [InlineData(1, "creation failed")]
    [InlineData(2, "role assignment failed")]
    public async Task Failed_admin_identity_result_is_credential_safe_and_stops_catalog(int rejectCall, string failure)
    {
        await using var fixture = new SeedFixture();
        fixture.Services.GetRequiredService<IdentityFailure>().RejectUserCall = rejectCall;
        var error = await Assert.ThrowsAsync<InvalidOperationException>(fixture.SeedAsync);
        Assert.Contains(failure, error.Message);
        Assert.DoesNotContain(SeedFixture.Email, error.ToString());
        Assert.DoesNotContain(SeedFixture.Password, error.ToString());
        fixture.Context.ChangeTracker.Clear();
        Assert.Empty(await fixture.Context.Categories.ToListAsync());
        Assert.Empty(await fixture.Context.SiteSettings.ToListAsync());
        var stored = await fixture.Users.FindByEmailAsync(SeedFixture.Email);
        if (stored != null)
            Assert.False(await fixture.Users.IsInRoleAsync(stored, "Admin"));
    }

    [Fact]
    public async Task Partial_categories_are_repaired_by_slug_without_overwriting_operator_edits()
    {
        await using var fixture = new SeedFixture();
        var electronics = new Category { Name = "Operator Electronics", Slug = "electronics", Description = "Custom", IsActive = false, DisplayOrder = 99 };
        fixture.Context.Categories.Add(electronics);
        await fixture.Context.SaveChangesAsync();
        var id = electronics.Id;
        await fixture.SeedAsync();
        await fixture.SeedAsync();
        fixture.Context.ChangeTracker.Clear();
        Assert.Equal(11, await fixture.Context.Categories.CountAsync());
        var stored = await fixture.Context.Categories.SingleAsync(c => c.Slug == "electronics");
        Assert.Equal(id, stored.Id);
        Assert.Equal("Operator Electronics", stored.Name);
        Assert.Equal("Custom", stored.Description);
        Assert.False(stored.IsActive);
        Assert.Equal(99, stored.DisplayOrder);
        Assert.Equal(id, (await fixture.Context.Categories.SingleAsync(c => c.Slug == "smartphones")).ParentCategoryId);
    }

    [Fact]
    public async Task Partial_products_are_repaired_by_sku_without_resetting_stock_or_operator_edits()
    {
        await using var fixture = new SeedFixture();
        await fixture.SeedAsync();
        var phone = await fixture.Context.Products.SingleAsync(p => p.SKU == "PHONE-001");
        var id = phone.Id;
        phone.Slug = "operator-phone";
        phone.Name = "Operator Phone";
        phone.Price = 123m;
        phone.StockQuantity = 7;
        var variant = await fixture.Context.ProductVariants.SingleAsync(v => v.SKU == "CLOTH-001-SW");
        variant.StockQuantity = 3;
        variant.Name = "Operator Variant";
        variant.PriceAdjustment = 8m;
        fixture.Context.ProductVariants.Remove(await fixture.Context.ProductVariants.SingleAsync(v => v.SKU == "CLOTH-001-MW"));
        var image = await fixture.Context.ProductImages.SingleAsync(i => i.ProductId == phone.Id && i.DisplayOrder == 1);
        image.Url = "/operator-image.png";
        image.AltText = "Operator Image";
        fixture.Context.ProductImages.Remove(await fixture.Context.ProductImages.SingleAsync(i => i.ProductId == phone.Id && i.DisplayOrder == 2));
        fixture.Context.Products.RemoveRange(await fixture.Context.Products.Where(p => p.SKU == "HOME-002" || p.SKU == "BOOK-002").ToListAsync());
        await fixture.Context.SaveChangesAsync();
        await fixture.SeedAsync();
        await fixture.SeedAsync();
        fixture.Context.ChangeTracker.Clear();
        Assert.Equal(20, await fixture.Context.Products.CountAsync());
        var stored = await fixture.Context.Products.SingleAsync(p => p.SKU == "PHONE-001");
        Assert.Equal(id, stored.Id);
        Assert.Equal("operator-phone", stored.Slug);
        Assert.Equal("Operator Phone", stored.Name);
        Assert.Equal(123m, stored.Price);
        Assert.Equal(7, stored.StockQuantity);
        Assert.Equal(90, (await fixture.Context.Products.SingleAsync(p => p.SKU == "HOME-002")).StockQuantity);
        Assert.Equal(55, (await fixture.Context.Products.SingleAsync(p => p.SKU == "BOOK-002")).StockQuantity);
        Assert.Equal(9, await fixture.Context.ProductVariants.CountAsync());
        var storedVariant = await fixture.Context.ProductVariants.SingleAsync(v => v.SKU == "CLOTH-001-SW");
        Assert.Equal(3, storedVariant.StockQuantity);
        Assert.Equal("Operator Variant", storedVariant.Name);
        Assert.Equal(8m, storedVariant.PriceAdjustment);
        Assert.Equal(60, (await fixture.Context.ProductVariants.SingleAsync(v => v.SKU == "CLOTH-001-MW")).StockQuantity);
        Assert.Equal(3, await fixture.Context.ProductImages.CountAsync());
        var storedImage = await fixture.Context.ProductImages.SingleAsync(i => i.ProductId == id && i.DisplayOrder == 1);
        Assert.Equal("/operator-image.png", storedImage.Url);
        Assert.Equal("Operator Image", storedImage.AltText);
        Assert.True(storedImage.IsPrimary);
        Assert.Equal(2, await fixture.Context.ProductImages.CountAsync(i => i.ProductId == id));
    }

    [Fact]
    public async Task Partial_settings_are_repaired_by_key_without_overwriting_values()
    {
        await using var fixture = new SeedFixture();
        fixture.Context.SiteSettings.Add(new SiteSetting { Key = "StoreName", Value = "Operator Store", DisplayName = "Operator Label", IsPublic = false });
        await fixture.Context.SaveChangesAsync();
        await fixture.SeedAsync();
        await fixture.SeedAsync();
        fixture.Context.ChangeTracker.Clear();
        Assert.Equal(12, await fixture.Context.SiteSettings.CountAsync());
        var setting = await fixture.Context.SiteSettings.SingleAsync(s => s.Key == "StoreName");
        Assert.Equal("Operator Store", setting.Value);
        Assert.Equal("Operator Label", setting.DisplayName);
        Assert.False(setting.IsPublic);
        Assert.Equal("8.5", (await fixture.Context.SiteSettings.SingleAsync(s => s.Key == "TaxRate")).Value);
    }

    [Fact]
    public async Task Partial_banners_are_repaired_by_slot_without_overwriting_operator_content()
    {
        await using var fixture = new SeedFixture();
        fixture.Context.Banners.Add(new Banner { Title = "Operator Campaign", Subtitle = "Custom", ImageUrl = "/custom.png", LinkUrl = "/custom", Position = "hero", DisplayOrder = 1, IsActive = false });
        await fixture.Context.SaveChangesAsync();
        await fixture.SeedAsync();
        await fixture.SeedAsync();
        fixture.Context.ChangeTracker.Clear();
        Assert.Equal(3, await fixture.Context.Banners.CountAsync());
        var banner = await fixture.Context.Banners.SingleAsync(b => b.Position == "hero" && b.DisplayOrder == 1);
        Assert.Equal("Operator Campaign", banner.Title);
        Assert.Equal("Custom", banner.Subtitle);
        Assert.Equal("/custom.png", banner.ImageUrl);
        Assert.Equal("/custom", banner.LinkUrl);
        Assert.False(banner.IsActive);
        Assert.Equal("New Arrivals", (await fixture.Context.Banners.SingleAsync(b => b.DisplayOrder == 2)).Title);
    }

    [Fact]
    public async Task Partial_coupons_are_repaired_by_code_without_resetting_usage_or_dates()
    {
        await using var fixture = new SeedFixture();
        var start = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var end = start.AddDays(10);
        fixture.Context.Coupons.Add(new Coupon { Code = "WELCOME10", Description = "Operator", DiscountValue = 3, TimesUsed = 42, UsageLimit = 77, StartDate = start, EndDate = end, IsActive = false });
        await fixture.Context.SaveChangesAsync();
        await fixture.SeedAsync();
        await fixture.SeedAsync();
        fixture.Context.ChangeTracker.Clear();
        Assert.Equal(3, await fixture.Context.Coupons.CountAsync());
        var coupon = await fixture.Context.Coupons.SingleAsync(c => c.Code == "WELCOME10");
        Assert.Equal("Operator", coupon.Description);
        Assert.Equal(3m, coupon.DiscountValue);
        Assert.Equal(42, coupon.TimesUsed);
        Assert.Equal(77, coupon.UsageLimit);
        Assert.Equal(start, coupon.StartDate);
        Assert.Equal(end, coupon.EndDate);
        Assert.False(coupon.IsActive);
        Assert.Equal(20m, (await fixture.Context.Coupons.SingleAsync(c => c.Code == "SUMMER20")).DiscountValue);
    }

    [Fact]
    public async Task Relational_seed_begins_transaction_before_first_identity_or_catalog_access_without_opening_connection()
    {
        var gate = new OfflineConnectionGate();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(Configuration(SeedFixture.Email, SeedFixture.Password));
        // Opening is unconditionally intercepted and throws before any socket/SQL operation.
        services.AddDbContext<ApplicationDbContext>(options => options
            .UseNpgsql("Host=offline.invalid;Database=offline;Username=synthetic;Password=synthetic")
            .AddInterceptors(gate));
        services.AddIdentityCore<ApplicationUser>().AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>();
        await using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        await Assert.ThrowsAsync<OfflineConnectionBlockedException>(() => DataSeeder.SeedAsync(provider));
        Assert.True(gate.TransactionWasFirst, "Relational seeding reached a query before beginning its transaction.");
    }

    [Fact]
    public async Task Configured_identity_password_policy_is_validated_before_database_access()
    {
        var gate = new OfflineConnectionGate();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(Configuration(SeedFixture.Email, "lowercase-only-password"));
        services.AddDbContext<ApplicationDbContext>(options => options
            .UseNpgsql("Host=offline.invalid;Database=offline;Username=synthetic;Password=synthetic")
            .AddInterceptors(gate));
        services.AddIdentityCore<ApplicationUser>().AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>();
        await using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => DataSeeder.SeedAsync(provider));
        Assert.Contains("BootstrapAdmin:Password", error.Message);
        Assert.DoesNotContain("lowercase-only-password", error.ToString());
    }

    private sealed class OfflineConnectionBlockedException : Exception;

    private sealed class OfflineConnectionGate : DbConnectionInterceptor
    {
        public bool TransactionWasFirst { get; private set; }
        public override ValueTask<InterceptionResult> ConnectionOpeningAsync(DbConnection connection,
            ConnectionEventData eventData, InterceptionResult result, CancellationToken cancellationToken = default)
        {
            TransactionWasFirst = new System.Diagnostics.StackTrace().GetFrames()
                .Any(frame => frame.GetMethod()?.DeclaringType?.FullName?.Contains("BeginTransactionAsync", StringComparison.Ordinal) == true
                    || frame.GetMethod()?.Name == "BeginTransactionAsync");
            throw new OfflineConnectionBlockedException();
        }

        public override InterceptionResult ConnectionOpening(DbConnection connection, ConnectionEventData eventData, InterceptionResult result)
            => throw new OfflineConnectionBlockedException();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("short-pass")]
    [InlineData("            ")]
    public async Task Invalid_bootstrap_password_is_rejected_before_resolving_database(string? password)
    {
        var services = new ServiceCollection();
        services.AddSingleton(Configuration(SeedFixture.Email, password));
        await using var provider = services.BuildServiceProvider();
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => DataSeeder.SeedAsync(provider));
        Assert.Contains("BootstrapAdmin:Password", error.Message);
        Assert.DoesNotContain(SeedFixture.Email, error.Message);
    }

    [Fact]
    public async Task Existing_admin_keeps_password_security_stamp_status_and_profile_on_rerun()
    {
        await using var fixture = new SeedFixture();
        Assert.True((await fixture.Roles.CreateAsync(new IdentityRole("Admin"))).Succeeded);
        const string operatorPassword = "Operator-Password2!";
        var admin = new ApplicationUser { UserName = SeedFixture.Email, Email = SeedFixture.Email, FirstName = "Operator", LastName = "Owner", IsActive = false, EmailConfirmed = false, RefreshToken = "offline-session" };
        Assert.True((await fixture.Users.CreateAsync(admin, operatorPassword)).Succeeded);
        Assert.True((await fixture.Users.AddToRoleAsync(admin, "Admin")).Succeeded);
        var hash = admin.PasswordHash;
        var stamp = admin.SecurityStamp;
        await fixture.SeedAsync();
        await fixture.SeedAsync();
        fixture.Context.ChangeTracker.Clear();
        var stored = (await fixture.Users.FindByEmailAsync(SeedFixture.Email))!;
        Assert.Equal(hash, stored.PasswordHash);
        Assert.Equal(stamp, stored.SecurityStamp);
        Assert.True(await fixture.Users.CheckPasswordAsync(stored, operatorPassword));
        Assert.False(await fixture.Users.CheckPasswordAsync(stored, SeedFixture.Password));
        Assert.Equal("Operator", stored.FirstName);
        Assert.Equal("Owner", stored.LastName);
        Assert.False(stored.IsActive);
        Assert.False(stored.EmailConfirmed);
        Assert.Equal("offline-session", stored.RefreshToken);
        Assert.Equal(new[] { "Admin" }, await fixture.Users.GetRolesAsync(stored));
        Assert.Equal(1, await fixture.Context.Users.CountAsync());
    }

    [Fact]
    public async Task Clean_seed_uses_configured_credentials_and_one_scoped_context_for_identity_and_catalog()
    {
        await using var fixture = new SeedFixture();
        await fixture.SeedAsync();
        var saves = fixture.Services.GetRequiredService<SaveAudit>();
        Assert.NotEmpty(saves.ContextIds);
        Assert.Single(saves.ContextIds.Distinct());
        Assert.Contains(typeof(ApplicationUser), saves.AddedTypes);
        Assert.Contains(typeof(IdentityRole), saves.AddedTypes);
        Assert.Contains(typeof(Product), saves.AddedTypes);
        Assert.Contains(typeof(Coupon), saves.AddedTypes);
        fixture.Context.ChangeTracker.Clear();
        var admin = (await fixture.Users.FindByEmailAsync(SeedFixture.Email))!;
        Assert.True(await fixture.Users.CheckPasswordAsync(admin, SeedFixture.Password));
        Assert.True(await fixture.Users.IsInRoleAsync(admin, "Admin"));
        Assert.Equal(2, await fixture.Context.Roles.CountAsync());
        var productIds = await fixture.Context.Products.OrderBy(p => p.SKU).Select(p => p.Id).ToListAsync();
        await fixture.SeedAsync();
        fixture.Context.ChangeTracker.Clear();
        Assert.Equal(productIds, await fixture.Context.Products.OrderBy(p => p.SKU).Select(p => p.Id).ToListAsync());
        Assert.Equal(1, await fixture.Context.Users.CountAsync());
    }

    private sealed class SaveAudit : SaveChangesInterceptor
    {
        public List<Guid> ContextIds { get; } = [];
        public HashSet<Type> AddedTypes { get; } = [];
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
            InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            var context = eventData.Context!;
            ContextIds.Add(context.ContextId.InstanceId);
            foreach (var entry in context.ChangeTracker.Entries().Where(entry => entry.State == EntityState.Added))
                AddedTypes.Add(entry.Entity.GetType());
            return ValueTask.FromResult(result);
        }
    }

    private sealed class IdentityFailure : IRoleValidator<IdentityRole>, IUserValidator<ApplicationUser>
    {
        public string? RejectedRole { get; set; }
        public int? RejectUserCall { get; set; }
        private int _userCalls;
        private static IdentityResult Failure() => IdentityResult.Failed(new IdentityError
        { Code = SeedFixture.Email, Description = SeedFixture.Password });
        public Task<IdentityResult> ValidateAsync(RoleManager<IdentityRole> manager, IdentityRole role) =>
            Task.FromResult(role.Name == RejectedRole ? Failure() : IdentityResult.Success);
        public Task<IdentityResult> ValidateAsync(UserManager<ApplicationUser> manager, ApplicationUser user) =>
            Task.FromResult(RejectUserCall != null && ++_userCalls == RejectUserCall ? Failure() : IdentityResult.Success);
    }

    private static IConfiguration Configuration(string? email, string? password) =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["BootstrapAdmin:Email"] = email,
            ["BootstrapAdmin:Password"] = password
        }).Build();

    private sealed class SeedFixture : IAsyncDisposable
    {
        public const string Email = "bootstrap@example.invalid";
        public const string Password = "Synthetic-Seed-Pass1!";
        private readonly ServiceProvider _provider;
        private readonly AsyncServiceScope _scope;
        public IServiceProvider Services => _scope.ServiceProvider;
        public ApplicationDbContext Context => Services.GetRequiredService<ApplicationDbContext>();
        public UserManager<ApplicationUser> Users => Services.GetRequiredService<UserManager<ApplicationUser>>();
        public RoleManager<IdentityRole> Roles => Services.GetRequiredService<RoleManager<IdentityRole>>();
        public SeedFixture()
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton(Configuration(Email, Password));
            services.AddSingleton<SaveAudit>();
            var databaseName = Guid.NewGuid().ToString();
            services.AddDbContext<ApplicationDbContext>((provider, options) => options.UseInMemoryDatabase(databaseName)
                .AddInterceptors(provider.GetRequiredService<SaveAudit>()));
            services.AddIdentityCore<ApplicationUser>(options => options.User.RequireUniqueEmail = true)
                .AddRoles<IdentityRole>().AddEntityFrameworkStores<ApplicationDbContext>();
            services.AddSingleton<IdentityFailure>();
            services.AddScoped<IRoleValidator<IdentityRole>>(provider => provider.GetRequiredService<IdentityFailure>());
            services.AddScoped<IUserValidator<ApplicationUser>>(provider => provider.GetRequiredService<IdentityFailure>());
            _provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
            _scope = _provider.CreateAsyncScope();
        }
        public Task SeedAsync() => DataSeeder.SeedAsync(_provider);
        public async ValueTask DisposeAsync()
        {
            await _scope.DisposeAsync();
            await _provider.DisposeAsync();
        }
    }
}

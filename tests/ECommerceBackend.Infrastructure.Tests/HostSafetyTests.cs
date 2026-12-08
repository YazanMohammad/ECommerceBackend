using System.Data.Common;
using ECommerceBackend.API.Controllers;
using ECommerceBackend.Infrastructure.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

[assembly: WebApplicationFactoryContentRoot(
    "ECommerceBackend.API, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null",
    "../../../../../src/ECommerceBackend.API", "ECommerceBackend.API.csproj", "0")]

namespace ECommerceBackend.Infrastructure.Tests;

public class HostSafetyTests
{
    internal static WebApplicationFactory<AuthController> Factory(NoStartupDatabaseAccess guard) =>
        new WebApplicationFactory<AuthController>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["DATABASE_URL"] = "postgresql://fixture:unused@ep-verification-pooler.eu-central-1.aws.neon.tech/ecommerce?sslmode=require",
                ["JwtSettings:Key"] = "integration-only-fixture-signing-key-not-for-production-74",
                ["JwtSettings:Issuer"] = "verification",
                ["JwtSettings:Audience"] = "verification",
            }));
            builder.ConfigureTestServices(services =>
                services.AddDbContext<ApplicationDbContext>(options => options.AddInterceptors(guard)));
        });

    [Fact]
    public void Normal_production_startup_never_opens_a_database_connection()
    {
        var guard = new NoStartupDatabaseAccess();
        using var factory = Factory(guard);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://api.example.test"), AllowAutoRedirect = false,
        });
        Assert.Equal(0, guard.Attempts);
    }

    [Theory]
    [InlineData("/admin", "GET")]
    [InlineData("/admin/users", "GET")]
    [InlineData("/_blazor/negotiate?negotiateVersion=1", "POST")]
    public async Task Legacy_admin_and_circuit_endpoints_are_unavailable_in_production(string path, string method)
    {
        var guard = new NoStartupDatabaseAccess();
        using var factory = Factory(guard);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://api.example.test"), AllowAutoRedirect = false,
        });
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        using var response = await client.SendAsync(request);
        Assert.Equal(System.Net.HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(0, guard.Attempts);
    }

    [Theory]
    [InlineData("BootstrapAdmin:Email")]
    [InlineData("BootstrapAdmin:Password")]
    public async Task Seeding_requires_explicit_bootstrap_credentials_before_accessing_the_database(string missingSetting)
    {
        var guard = new NoStartupDatabaseAccess();
        using var initial = Factory(guard);
        using var factory = initial.WithWebHostBuilder(builder => builder.ConfigureAppConfiguration((_, config) =>
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["BootstrapAdmin:Email"] = "fixture-owner@example.test",
                ["BootstrapAdmin:Password"] = "FixtureOnly-not-a-real-account!74",
                [missingSetting] = "",
            })));
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            ECommerceBackend.Infrastructure.Data.Seeds.DataSeeder.SeedAsync(factory.Services));
        Assert.Contains(missingSetting, error.Message);
        Assert.Equal(0, guard.Attempts);
    }

    [Fact]
    public async Task Health_is_public_liveness_without_database_access()
    {
        var guard = new NoStartupDatabaseAccess();
        using var factory = Factory(guard);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://api.example.test"), AllowAutoRedirect = false,
        });
        using var response = await client.GetAsync("/health");
        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(0, guard.Attempts);
    }

    [Fact]
    public async Task Invalid_registration_is_validated_before_any_database_access()
    {
        var guard = new NoStartupDatabaseAccess();
        using var factory = Factory(guard);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://api.example.test"), AllowAutoRedirect = false,
        });
        using var response = await System.Net.Http.Json.HttpClientJsonExtensions.PostAsJsonAsync(client, "/api/auth/register", new
        {
            firstName = "", lastName = "", email = "not-an-email", password = "x", confirmPassword = "different",
        });
        Assert.Equal(System.Net.HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, guard.Attempts);
        using var payload = System.Text.Json.JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Validation failed.", payload.RootElement.GetProperty("message").GetString());
    }

    [Theory]
    [InlineData("JwtSettings:Key", "")]
    [InlineData("JwtSettings:Key", "short")]
    [InlineData("DATABASE_URL", "")]
    [InlineData("DATABASE_URL", "not-a-uri")]
    public void Production_rejects_missing_or_invalid_server_configuration_without_database_access(string setting, string value)
    {
        var guard = new NoStartupDatabaseAccess();
        using var initial = Factory(guard);
        using var factory = initial.WithWebHostBuilder(builder => builder.ConfigureAppConfiguration((_, config) =>
            config.AddInMemoryCollection(new Dictionary<string, string?> { [setting] = value })));
        var error = Assert.Throws<InvalidOperationException>(() => factory.CreateClient());
        Assert.Contains(setting, error.Message);
        Assert.Equal(0, guard.Attempts);
    }

    [Fact]
    public async Task Seeder_does_not_apply_schema_migrations()
    {
        var guard = new NoStartupDatabaseAccess();
        var migrationGuard = new RejectImplicitMigrations();
        using var efServices = new ServiceCollection().AddEntityFrameworkNpgsql()
            .AddSingleton<Microsoft.EntityFrameworkCore.Migrations.IMigrator>(migrationGuard).BuildServiceProvider();
        using var initial = Factory(guard);
        using var factory = initial.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["BootstrapAdmin:Email"] = "fixture-owner@example.test",
                ["BootstrapAdmin:Password"] = "FixtureOnly-not-a-real-account!74",
            }));
            builder.ConfigureTestServices(services => services.AddDbContext<ApplicationDbContext>(options =>
                options.UseInternalServiceProvider(efServices)));
        });
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            ECommerceBackend.Infrastructure.Data.Seeds.DataSeeder.SeedAsync(factory.Services));
        Assert.Equal(0, migrationGuard.Attempts);
    }

    private sealed class RejectImplicitMigrations : Microsoft.EntityFrameworkCore.Migrations.IMigrator
    {
        public int Attempts;
        public void Migrate(string? targetMigration = null) { Attempts++; throw new InvalidOperationException("Seeding must not migrate schema."); }
        public Task MigrateAsync(string? targetMigration = null, CancellationToken cancellationToken = default)
        { Migrate(targetMigration); return Task.CompletedTask; }
        public string GenerateScript(string? fromMigration = null, string? toMigration = null,
            Microsoft.EntityFrameworkCore.Migrations.MigrationsSqlGenerationOptions options = Microsoft.EntityFrameworkCore.Migrations.MigrationsSqlGenerationOptions.Default)
            => throw new NotSupportedException();
        public bool HasPendingModelChanges() => throw new NotSupportedException();
    }

    internal sealed class NoStartupDatabaseAccess : DbConnectionInterceptor
    {
        public int Attempts;
        private InvalidOperationException Denied()
        {
            Interlocked.Increment(ref Attempts);
            return new InvalidOperationException("Normal host startup attempted database access; migrations and seeds must be explicit.");
        }
        public override InterceptionResult ConnectionOpening(DbConnection connection, ConnectionEventData eventData, InterceptionResult result)
            => throw Denied();
        public override ValueTask<InterceptionResult> ConnectionOpeningAsync(DbConnection connection, ConnectionEventData eventData, InterceptionResult result, CancellationToken cancellationToken = default)
            => throw Denied();
    }
}

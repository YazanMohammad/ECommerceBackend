using System.Data.Common;
using ECommerceBackend.Infrastructure;
using ECommerceBackend.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ECommerceBackend.Infrastructure.Tests;

public class DatabaseConfigurationTests
{
    [Fact]
    public void Neon_URL_selects_PostgreSQL_with_verified_TLS_and_a_bounded_pool_without_connecting()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["DATABASE_URL"] = "postgresql://fixture:unused@ep-verification-pooler.eu-central-1.aws.neon.tech/ecommerce?sslmode=require&connect_timeout=15",
            ["JwtSettings:Key"] = "integration-only-fixture-signing-key-not-for-production-74",
            ["JwtSettings:Issuer"] = "verification",
            ["JwtSettings:Audience"] = "verification",
        }).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddInfrastructure(configuration);
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.Equal("Npgsql.EntityFrameworkCore.PostgreSQL", context.Database.ProviderName);
        var parsed = new DbConnectionStringBuilder { ConnectionString = context.Database.GetDbConnection().ConnectionString };
        var options = parsed.Keys.Cast<string>().ToDictionary(key => key.Replace(" ", "").ToLowerInvariant(), key => parsed[key].ToString());
        Assert.True(options.TryGetValue("sslmode", out var ssl) && ssl == "VerifyFull", "The runtime must enforce verified TLS.");
        Assert.True((options.TryGetValue("maximumpoolsize", out var cap) || options.TryGetValue("maxpoolsize", out cap)) && cap == "10", "The runtime pool must be capped at ten connections.");
        Assert.True(options.TryGetValue("timeout", out var timeout) && timeout == "15", "Connection timeout must be bounded.");
        Assert.True(options.TryGetValue("host", out var host) && host == "ep-verification-pooler.eu-central-1.aws.neon.tech");
    }
}

using System.Reflection;
using ECommerceBackend.Domain.Interfaces;
using ECommerceBackend.Infrastructure.Data;
using ECommerceBackend.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Xunit;

namespace ECommerceBackend.Infrastructure.Tests;

public sealed class PostgresFactAttribute : FactAttribute
{
    public PostgresFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ECOMMERCE_TEST_DATABASE_URL")))
            Skip = "Requires explicitly supplied isolated ECommerce Neon test database.";
    }
}

public class TransactionTests
{
    private static ApplicationDbContext Context()
    {
        Assert.Equal("autumn-dream-40460155", Environment.GetEnvironmentVariable("ECOMMERCE_TEST_PROJECT_ID"));
        var url = Environment.GetEnvironmentVariable("ECOMMERCE_TEST_DATABASE_URL");
        var uri = new Uri(url!);
        Assert.Equal("/ecommerce", uri.AbsolutePath);
        Assert.Equal("ecommerce_owner", Uri.UnescapeDataString(uri.UserInfo.Split(':', 2)[0]));
        return new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(PostgresConnection.FromUri(url)).Options);
    }

    private static Func<Func<Task<string>>, CancellationToken, Task<string>> Execute(UnitOfWork unit)
    {
        var definition = typeof(IUnitOfWork).GetMethod("ExecuteSerializableAsync");
        Assert.NotNull(definition);
        return definition.MakeGenericMethod(typeof(string))
            .CreateDelegate<Func<Func<Task<string>>, CancellationToken, Task<string>>>(unit);
    }

    [Fact]
    public async Task Fixture_work_can_use_the_checkout_transaction_contract_without_a_real_database()
    {
        await using var context = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        using var unit = new UnitOfWork(context);
        var execute = Execute(unit);
        var calls = 0;
        var value = await execute(() => { calls++; return Task.FromResult("fixture-result"); }, CancellationToken.None);
        Assert.Equal("fixture-result", value);
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task Serialization_conflicts_retry_with_discarded_tracked_state()
    {
        await using var context = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        using var unit = new UnitOfWork(context);
        var execute = Execute(unit);
        var calls = 0;
        var result = await execute(() =>
        {
            calls++;
            if (calls == 1)
            {
                context.Products.Add(new ECommerceBackend.Domain.Entities.Product { Name = "discarded fixture" });
                throw new Npgsql.PostgresException("simulated serialization conflict", "ERROR", "ERROR", "40001");
            }
            Assert.Empty(context.ChangeTracker.Entries());
            return Task.FromResult("retried");
        }, CancellationToken.None);
        Assert.Equal("retried", result);
        Assert.Equal(2, calls);
    }

    [PostgresFact]
    public async Task Checkout_work_is_run_in_a_serializable_database_transaction()
    {
        await using var context = Context();
        using var unit = new UnitOfWork(context);
        var execute = Execute(unit);
        var isolation = await execute(async () =>
        {
            Assert.NotNull(context.Database.CurrentTransaction);
            await using var command = context.Database.GetDbConnection().CreateCommand();
            command.Transaction = context.Database.CurrentTransaction.GetDbTransaction();
            command.CommandText = "SHOW transaction_isolation";
            return (string)(await command.ExecuteScalarAsync())!;
        }, CancellationToken.None);
        Assert.Equal("serializable", isolation);
        Assert.Null(context.Database.CurrentTransaction);
    }
}

using System.Text.Json;
using ECommerceBackend.Application;
using ECommerceBackend.Infrastructure;
using ECommerceBackend.Infrastructure.Data;
using ECommerceBackend.Infrastructure.Data.Seeds;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.DataProtection;
using Npgsql;

if (args.Length == 1 && args[0] == "--help")
{
    Console.WriteLine("ECommerce maintenance: migrate | seed | inspect");
    Console.WriteLine("Uses explicitly supplied server environment variables; never loads .env automatically or starts the API.");
    return 0;
}
if (args.Length != 1 || args[0] is not ("migrate" or "seed" or "inspect"))
{
    Console.Error.WriteLine("Usage: ECommerceBackend.Maintenance migrate | seed | inspect");
    return 2;
}
try
{
    var configuration = new ConfigurationBuilder().AddEnvironmentVariables().Build();
    if (configuration["ECOMMERCE_PROJECT_ID"] != "autumn-dream-40460155")
        throw new InvalidOperationException("Explicit ECOMMERCE_PROJECT_ID=autumn-dream-40460155 authorization is required.");
    var direct = configuration["DIRECT_URL"];
    var url = args[0] == "seed" ? configuration["DATABASE_URL"]
        : !string.IsNullOrWhiteSpace(direct) ? direct : configuration["DATABASE_URL"];
    var connectionString = PostgresConnection.FromUri(url, args[0] == "seed" ? "DATABASE_URL" : "DIRECT_URL or DATABASE_URL");
    var connectionSettings = new NpgsqlConnectionStringBuilder(connectionString);
    if (connectionSettings.Database != "ecommerce" || connectionSettings.Username != "ecommerce_owner")
        throw new InvalidOperationException("Maintenance is restricted to the isolated ecommerce database and ecommerce_owner role.");
    if (args[0] == "migrate" && connectionSettings.Host!.Contains("-pooler.", StringComparison.OrdinalIgnoreCase))
        throw new InvalidOperationException("Migrations require a direct, non-pooled DIRECT_URL.");

    await using var context = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseNpgsql(connectionString).Options);
    await context.Database.OpenConnectionAsync();
    await using (var command = context.Database.GetDbConnection().CreateCommand())
    {
        command.CommandText = "SELECT current_database(), current_user";
        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync() || reader.GetString(0) != "ecommerce" || reader.GetString(1) != "ecommerce_owner")
            throw new InvalidOperationException("Connected database/role does not match the authorized ECommerce target.");
    }
    if (args[0] == "migrate")
    {
        await context.Database.MigrateAsync();
        Console.WriteLine(JsonSerializer.Serialize(new { operation = "migrate", applied = await context.Database.GetAppliedMigrationsAsync() }));
    }
    else if (args[0] == "seed")
    {
        if ((await context.Database.GetPendingMigrationsAsync()).Any())
            throw new InvalidOperationException("Apply the explicit migrate command before seeding.");
        await context.Database.CloseConnectionAsync();
        configuration["DATABASE_URL"] = url;
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging(logging => logging.AddSimpleConsole().SetMinimumLevel(LogLevel.Warning));
        services.AddDataProtection().UseEphemeralDataProtectionProvider();
        services.AddApplication();
        services.AddInfrastructure(configuration);
        await using var provider = services.BuildServiceProvider();
        await DataSeeder.SeedAsync(provider);
        Console.WriteLine(JsonSerializer.Serialize(new { operation = "seed", completed = true }));
    }
    else
    {
        var counts = new SortedDictionary<string, long>();
        foreach (var table in context.Model.GetEntityTypes().Select(entity => entity.GetTableName()).OfType<string>().Distinct().Order())
        {
            await using var command = context.Database.GetDbConnection().CreateCommand();
            // Identifiers come only from the compiled model, not a request, and are quoted.
            command.CommandText = "SELECT count(*) FROM " + new NpgsqlCommandBuilder().QuoteIdentifier(table);
            counts[table] = (long)(await command.ExecuteScalarAsync())!;
        }
        Console.WriteLine(JsonSerializer.Serialize(new { operation = "inspect", database = "ecommerce", applied = await context.Database.GetAppliedMigrationsAsync(), counts }));
    }
    return 0;
}
catch (InvalidOperationException error)
{
    Console.Error.WriteLine(error.Message);
    return 1;
}
catch (Exception error)
{
    Console.Error.WriteLine("Maintenance failed (" + error.GetType().Name + "). No connection strings or token values are logged.");
    return 1;
}

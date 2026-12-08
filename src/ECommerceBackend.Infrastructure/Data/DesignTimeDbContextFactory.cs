using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ECommerceBackend.Infrastructure.Data;

public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext(string[] args)
    {
        var url = Environment.GetEnvironmentVariable("DIRECT_URL")
            ?? Environment.GetEnvironmentVariable("DATABASE_URL");
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(PostgresConnection.FromUri(url, "DIRECT_URL or DATABASE_URL"))
            .Options;
        return new ApplicationDbContext(options);
    }
}

using System.Diagnostics;
using Xunit;

namespace ECommerceBackend.Infrastructure.Tests;

public class MaintenanceCommandTests
{
    private static async Task<(int ExitCode, string Output)> Run(string command, IReadOnlyDictionary<string, string>? environment = null)
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../"));
        var start = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = root, RedirectStandardOutput = true, RedirectStandardError = true,
            UseShellExecute = false, CreateNoWindow = true,
        };
        foreach (var argument in new[] { "run", "--project", Path.Combine(root, "tools/ECommerceBackend.Maintenance/ECommerceBackend.Maintenance.csproj"), "--configuration", "Release", "--", command })
            start.ArgumentList.Add(argument);
        foreach (var key in new[] { "DATABASE_URL", "DIRECT_URL", "ECOMMERCE_PROJECT_ID", "BootstrapAdmin__Email", "BootstrapAdmin__Password" })
            start.Environment.Remove(key);
        if (environment != null)
            foreach (var pair in environment) start.Environment[pair.Key] = pair.Value;
        using var process = Process.Start(start)!;
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        try
        {
            await process.WaitForExitAsync(new CancellationTokenSource(TimeSpan.FromSeconds(60)).Token);
            return (process.ExitCode, await stdout + await stderr);
        }
        finally { if (!process.HasExited) { process.Kill(entireProcessTree: true); await process.WaitForExitAsync(); } }
    }

    [Theory]
    [InlineData("migrate")]
    [InlineData("seed")]
    [InlineData("inspect")]
    public async Task Maintenance_operations_require_explicit_project_authorization_before_database_access(string command)
    {
        var result = await Run(command);
        Assert.Equal(1, result.ExitCode);
        Assert.Contains("ECOMMERCE_PROJECT_ID", result.Output);
        Assert.DoesNotContain("Now listening", result.Output);
    }

    [Theory]
    [InlineData("inspect", "", "PostgreSQL URI")]
    [InlineData("inspect", "postgresql://other_role:fixture@unused.invalid/ecommerce", "restricted")]
    [InlineData("migrate", "postgresql://ecommerce_owner:fixture@ep-fixture-pooler.aws.invalid/ecommerce", "non-pooled")]
    public async Task Maintenance_rejects_missing_or_wrong_target_configuration_before_connecting(string command, string uri, string expected)
    {
        var result = await Run(command, new Dictionary<string, string>
        {
            ["ECOMMERCE_PROJECT_ID"] = "autumn-dream-40460155",
            ["DATABASE_URL"] = uri, ["DIRECT_URL"] = uri,
        });
        Assert.Equal(1, result.ExitCode);
        Assert.Contains(expected, result.Output);
        Assert.DoesNotContain("Now listening", result.Output);
    }

    [Fact]
    public async Task Maintenance_help_is_available_without_credentials_or_starting_the_API()
    {
        var result = await Run("--help");
        Assert.Equal(0, result.ExitCode);
        Assert.Contains("migrate", result.Output);
        Assert.Contains("seed", result.Output);
        Assert.Contains("inspect", result.Output);
        Assert.DoesNotContain("Now listening", result.Output);
    }
}

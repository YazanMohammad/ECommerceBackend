using System.Reflection;
using Xunit;
using Xunit.Abstractions;

namespace ECommerceBackend.Infrastructure.Tests;

[CollectionDefinition("LiveTargetGuardEnvironment", DisableParallelization = true)]
public sealed class LiveTargetGuardEnvironmentCollection;

// Constructor-only probes: fake credentials; never open a connection or construct fixture data.
[Collection("LiveTargetGuardEnvironment")]
public sealed class LivePostgresTargetGuardTests
{
    private const string VerifiedDirectHost = "ep-young-wind-b95tnnk9.c-7.eu-central-1.aws.neon.tech";

    [Theory]
    [InlineData("ep-unrelated-project.c-7.eu-central-1.aws.neon.tech")]
    [InlineData("ep-young-wind-b95tnnk9.c-7.eu-central-1.aws.neon.tech.attacker.invalid")]
    [InlineData("ep-young-wind-b95tnnk9-pooler.c-7.eu-central-1.aws.neon.tech")]
    public void Rejects_unverified_host_before_any_connection(string host)
    {
        WithTarget(host, () =>
        {
            var error = Assert.Throws<TargetInvocationException>(CreateUnconnectedFixture);
            var rejection = Assert.IsType<InvalidOperationException>(error.InnerException);
            Assert.Contains("verified ECommerce endpoint", rejection.Message, StringComparison.Ordinal);
        });
    }

    [Theory]
    [InlineData(VerifiedDirectHost)]
    [InlineData("EP-YOUNG-WIND-B95TNNK9.C-7.EU-CENTRAL-1.AWS.NEON.TECH")]
    public void Accepts_only_the_verified_direct_host_without_connecting(string host)
        => WithTarget(host, () => Assert.NotNull(CreateUnconnectedFixture()));

    private static object CreateUnconnectedFixture()
    {
        var type = typeof(LivePostgresCommerceTests).GetNestedType("LiveFixture", BindingFlags.NonPublic)!;
        var constructor = type.GetConstructor(BindingFlags.NonPublic | BindingFlags.Instance,
            binder: null, types: [typeof(ITestOutputHelper)], modifiers: null)!;
        return constructor.Invoke([new QuietOutput()]);
    }

    private static void WithTarget(string host, Action assertion)
    {
        const string projectKey = "ECOMMERCE_TEST_PROJECT_ID";
        const string uriKey = "ECOMMERCE_TEST_DATABASE_URL";
        var oldProject = Environment.GetEnvironmentVariable(projectKey);
        var oldUri = Environment.GetEnvironmentVariable(uriKey);
        try
        {
            Environment.SetEnvironmentVariable(projectKey, "autumn-dream-40460155");
            // Random synthetic value is never used against any server.
            Environment.SetEnvironmentVariable(uriKey,
                $"postgresql://ecommerce_owner:{Guid.NewGuid():N}@{host}/ecommerce?sslmode=verify-full");
            assertion();
        }
        finally
        {
            Environment.SetEnvironmentVariable(projectKey, oldProject);
            Environment.SetEnvironmentVariable(uriKey, oldUri);
        }
    }

    private sealed class QuietOutput : ITestOutputHelper
    {
        public void WriteLine(string message) { }
        public void WriteLine(string format, params object[] args) { }
    }
}

using System.Text.Json;
using ECommerceBackend.Application.DTOs.Coupons;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace ECommerceBackend.Infrastructure.Tests;

public class ApiContractTests
{
    [Fact]
    public void Checked_in_settings_do_not_supply_signing_or_database_credentials()
    {
        var path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../src/ECommerceBackend.API/appsettings.json"));
        using var settings = JsonDocument.Parse(File.ReadAllText(path));
        Assert.True(string.IsNullOrWhiteSpace(settings.RootElement.GetProperty("JwtSettings").GetProperty("Key").GetString()),
            "Signing keys must come from server-only configuration, never checked-in defaults.");
        if (settings.RootElement.TryGetProperty("ConnectionStrings", out var connections))
            Assert.True(connections.EnumerateObject().All(property => string.IsNullOrWhiteSpace(property.Value.GetString())),
                "Database credentials must come from server-only configuration, never checked-in defaults.");
    }

    [Fact]
    public async Task Update_DTOs_also_use_their_inherited_creation_validation_rules()
    {
        var services = new ServiceCollection();
        ECommerceBackend.Application.DependencyInjection.AddApplication(services);
        using var provider = services.BuildServiceProvider();
        var http = new Microsoft.AspNetCore.Http.DefaultHttpContext { RequestServices = provider };
        var action = new Microsoft.AspNetCore.Mvc.ActionContext(http, new Microsoft.AspNetCore.Routing.RouteData(),
            new Microsoft.AspNetCore.Mvc.Controllers.ControllerActionDescriptor());
        var filters = new List<Microsoft.AspNetCore.Mvc.Filters.IFilterMetadata>();
        var controller = new object();
        var executing = new Microsoft.AspNetCore.Mvc.Filters.ActionExecutingContext(action, filters,
            new Dictionary<string, object?> { ["dto"] = new ECommerceBackend.Application.DTOs.Categories.UpdateCategoryDto { Name = "" } }, controller);
        var filter = new ECommerceBackend.API.Middleware.RequestValidationFilter();
        await Assert.ThrowsAsync<FluentValidation.ValidationException>(() => filter.OnActionExecutionAsync(executing,
            () => Task.FromResult(new Microsoft.AspNetCore.Mvc.Filters.ActionExecutedContext(action, filters, controller))));
    }

    [Theory]
    [InlineData("2030-01-02", "2030-01-02T00:00:00Z")]
    [InlineData("2030-01-02T03:00:00+03:00", "2030-01-02T00:00:00Z")]
    public void Coupon_input_dates_are_UTC_instants(string input, string expected)
    {
        var guard = new HostSafetyTests.NoStartupDatabaseAccess();
        using var factory = HostSafetyTests.Factory(guard);
        var options = factory.Services.GetRequiredService<IOptions<Microsoft.AspNetCore.Mvc.JsonOptions>>().Value.JsonSerializerOptions;
        var dto = JsonSerializer.Deserialize<CreateCouponDto>("{\"startDate\":\"" + input + "\"}", options)!;
        Assert.Equal(DateTimeKind.Utc, dto.StartDate.Kind);
        Assert.Equal(DateTime.Parse(expected, null, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal), dto.StartDate);
        Assert.Equal(0, guard.Attempts);
    }
}

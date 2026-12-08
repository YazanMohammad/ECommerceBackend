using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ECommerceBackend.Infrastructure.Tests;

public class TimestampInputTests
{
    private static DateTime ReadToken(string token)
    {
        var reader = new Utf8JsonReader(Encoding.UTF8.GetBytes(token));
        Assert.True(reader.Read());
        return new ECommerceBackend.API.Serialization.UtcDateTimeConverter().Read(ref reader, typeof(DateTime), new JsonSerializerOptions());
    }

    [Theory]
    [InlineData("123")]
    [InlineData("true")]
    [InlineData("{}")]
    [InlineData("[]")]
    [InlineData("null")]
    public void Converter_rejects_wrong_token_types_with_JsonException(string token)
        => Assert.Throws<JsonException>(() => ReadToken(token));

    [Theory]
    [InlineData("123")]
    [InlineData("true")]
    [InlineData("{}")]
    [InlineData("[]")]
    [InlineData("null")]
    public async Task Wrong_type_timestamps_return_JSON_model_validation_errors_without_database_access(string token)
    {
        var guard = new HostSafetyTests.NoStartupDatabaseAccess();
        using var initial = HostSafetyTests.Factory(guard);
        using var factory = initial.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddControllers().AddApplicationPart(typeof(TimestampProbeController).Assembly)));
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://api.example.test"), AllowAutoRedirect = false,
        });
        using var content = new StringContent("{\"startDate\":" + token + "}", Encoding.UTF8, "application/json");
        using var response = await client.PostAsync("/_verification/timestamps", content);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var payload = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(payload.RootElement.GetProperty("errors").TryGetProperty("$.startDate", out _));
        Assert.Equal(0, guard.Attempts);
    }
}

// This endpoint exists only in the test assembly and is added explicitly to the test host.
[ApiController]
[Route("_verification/timestamps")]
public sealed class TimestampProbeController : ControllerBase
{
    [HttpPost]
    public IActionResult Post(TimestampProbeDto dto) => Ok();
}

public sealed class TimestampProbeDto
{
    public DateTime StartDate { get; set; }
}

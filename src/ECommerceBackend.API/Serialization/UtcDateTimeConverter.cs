using System.Text.Json;
using System.Text.Json.Serialization;

namespace ECommerceBackend.API.Serialization;

// Scheduling timestamps use UTC. A date-only/offset-free input is interpreted as UTC,
// not the web server's local timezone. Explicit offsets preserve their actual instant.
public sealed class UtcDateTimeConverter : JsonConverter<DateTime>
{
    public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String || !reader.TryGetDateTime(out var value)) throw new JsonException("Expected an ISO 8601 date or timestamp.");
        return Utc(value);
    }

    public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
        => writer.WriteStringValue(Utc(value));

    private static DateTime Utc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc),
    };
}

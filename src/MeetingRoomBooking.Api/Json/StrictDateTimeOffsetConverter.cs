using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MeetingRoomBooking.Api.Json;

/// <summary>
/// Accepts only ISO 8601 date-times with an explicit offset or <c>Z</c>, so the server never guesses a time zone.
/// </summary>
internal sealed class StrictDateTimeOffsetConverter : JsonConverter<DateTimeOffset>
{
    private const string FormatError =
        "Value must be an ISO 8601 date-time with an explicit offset or 'Z', e.g. 2026-12-08T10:00:00Z.";

    public override DateTimeOffset Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String)
        {
            throw new JsonException(FormatError);
        }

        var text = reader.GetString()!;

        if (!DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var parsed)
            || parsed.Kind == DateTimeKind.Unspecified
            || !reader.TryGetDateTimeOffset(out var value))
        {
            throw new JsonException(FormatError);
        }

        return value;
    }

    public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value);
}

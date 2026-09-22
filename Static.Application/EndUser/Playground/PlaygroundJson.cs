using System.Text.Json;

namespace Static.Application.EndUser.Playground;

/// <summary>Helpers for the jsonb payload columns used by playground entities.</summary>
internal static class PlaygroundJson
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    /// <summary>Parses stored JSON into a detached element, falling back when the value is empty or invalid.</summary>
    public static JsonElement Parse(string? json, string fallback = "[]")
    {
        try
        {
            using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(json) ? fallback : json);
            return doc.RootElement.Clone();
        }
        catch (JsonException)
        {
            using var doc = JsonDocument.Parse(fallback);
            return doc.RootElement.Clone();
        }
    }

    public static List<T> ParseList<T>(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return [];
        try
        {
            return JsonSerializer.Deserialize<List<T>>(json, Options) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    public static string Serialize<T>(T value) => JsonSerializer.Serialize(value, Options);

    public static bool IsArray(JsonElement element) => element.ValueKind == JsonValueKind.Array;

    public static bool IsStringArray(JsonElement element) =>
        element.ValueKind == JsonValueKind.Array &&
        element.EnumerateArray().All(e => e.ValueKind == JsonValueKind.String);
}

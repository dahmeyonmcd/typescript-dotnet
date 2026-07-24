using System.Text.Json;

namespace TypeScript.NET.Runtime;

/// <summary>
/// Shared JSON marshaling used by runtimes that exchange values with JavaScript over a
/// text boundary (Node subprocess, WebView bridge). Numbers arrive as <see cref="double"/>,
/// matching the JavaScript number model and the <c>number -&gt; double</c> type mapping.
/// </summary>
public static class JsonConversion
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    /// <summary>Serializes host arguments into a JSON array for transport to JavaScript.</summary>
    public static string SerializeArguments(object?[] args) =>
        JsonSerializer.Serialize(args ?? Array.Empty<object?>(), Options);

    /// <summary>Deserializes a JSON value into the requested CLR type.</summary>
    public static T Deserialize<T>(string json) =>
        JsonSerializer.Deserialize<T>(json, Options)!;

    /// <summary>Converts a JSON value into a natural CLR object (double / string / bool / object?[] / null).</summary>
    public static object? ToClrObject(string json)
    {
        using var doc = JsonDocument.Parse(json);
        return ToClrObject(doc.RootElement);
    }

    private static object? ToClrObject(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.Number => element.GetDouble(),
        JsonValueKind.String => element.GetString(),
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        JsonValueKind.Null or JsonValueKind.Undefined => null,
        JsonValueKind.Array => element.EnumerateArray().Select(ToClrObject).ToArray(),
        _ => element.GetRawText(),
    };
}

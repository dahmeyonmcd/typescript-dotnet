using TypeScript.NET.IR;

namespace TypeScript.NET.Generator.CSharp;

/// <summary>Maps TypeScript IR types to their idiomatic C# equivalents.</summary>
public static class CSharpTypeMapper
{
    public static string Map(TsType type)
    {
        string csharp = type.Name switch
        {
            "number" => "double",
            "string" => "string",
            "boolean" => "bool",
            "void" => "void",
            "any" or "unknown" => "object?",
            "null" or "undefined" => "object?",
            _ => "object?", // user-defined / structural types cross the boundary as objects
        };
        return type.IsArray ? $"{csharp}[]" : csharp;
    }

    /// <summary>Converts a camelCase TypeScript identifier to a PascalCase C# member name.</summary>
    public static string ToPascalCase(string name) =>
        string.IsNullOrEmpty(name) ? name : char.ToUpperInvariant(name[0]) + name[1..];
}

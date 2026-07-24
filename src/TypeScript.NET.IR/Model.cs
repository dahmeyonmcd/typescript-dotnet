namespace TypeScript.NET.IR;

/// <summary>A resolved TypeScript type reference from the intermediate representation (IR).</summary>
/// <param name="Name">The TypeScript type name (e.g. <c>number</c>, <c>string</c>, <c>boolean</c>, <c>void</c>).</param>
/// <param name="IsArray">True when the type is an array (<c>T[]</c>).</param>
public sealed record TsType(string Name, bool IsArray = false)
{
    public static readonly TsType Number = new("number");
    public static readonly TsType String = new("string");
    public static readonly TsType Boolean = new("boolean");
    public static readonly TsType Void = new("void");
    public static readonly TsType Any = new("any");

    public override string ToString() => IsArray ? $"{Name}[]" : Name;
}

/// <summary>A single parameter of an exported TypeScript function.</summary>
public sealed record TsParameter(string Name, TsType Type);

/// <summary>An exported, top-level TypeScript function discovered by the parser.</summary>
public sealed record TsFunction(string Name, IReadOnlyList<TsParameter> Parameters, TsType ReturnType)
{
    /// <summary>The function's arity (parameter count).</summary>
    public int Arity => Parameters.Count;
}

/// <summary>
/// The intermediate representation of a parsed TypeScript module: its exported surface
/// (functions) plus the transpiled JavaScript that implements them.
/// </summary>
/// <param name="Name">A PascalCase name derived from the source file, used for the generated class.</param>
/// <param name="Functions">The exported functions that become public members.</param>
/// <param name="JavaScript">Runnable JavaScript (type annotations stripped) for a JavaScript runtime.</param>
public sealed record TsModule(string Name, IReadOnlyList<TsFunction> Functions, string JavaScript);

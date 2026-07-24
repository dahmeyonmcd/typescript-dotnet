using TypeScript.NET.IR;

namespace TypeScript.NET.CodeGeneration;

/// <summary>
/// Produces source text (bindings, documentation, ...) for a parsed TypeScript module.
/// Implementations are registered by <see cref="Name"/> and selected on the command line.
/// </summary>
public interface ICodeGenerator
{
    /// <summary>Stable identifier used to select this generator (e.g. <c>csharp</c>, <c>fsharp</c>, <c>markdown</c>).</summary>
    string Name { get; }

    /// <summary>File extension (without the dot) for the generated artifact, e.g. <c>cs</c>.</summary>
    string FileExtension { get; }

    /// <summary>Generates the artifact for <paramref name="module"/>.</summary>
    string Generate(TsModule module, GeneratorOptions options);
}

/// <summary>Options common to every code generator.</summary>
/// <param name="Namespace">Target namespace / module name for language generators.</param>
public sealed record GeneratorOptions(string Namespace = "TypeScript.NET.Generated")
{
    public static readonly GeneratorOptions Default = new();
}

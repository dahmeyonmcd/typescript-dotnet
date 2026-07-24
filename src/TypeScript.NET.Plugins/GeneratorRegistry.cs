using TypeScript.NET.CodeGeneration;
using TypeScript.NET.Generator.CSharp;
using TypeScript.NET.Generator.FSharp;
using TypeScript.NET.Generator.Markdown;

namespace TypeScript.NET.Plugins;

/// <summary>
/// Discovers the available <see cref="ICodeGenerator"/> implementations and resolves them by name.
/// New generators can be added at runtime with <see cref="Register"/>.
/// </summary>
public sealed class GeneratorRegistry
{
    private readonly Dictionary<string, ICodeGenerator> _generators = new(StringComparer.OrdinalIgnoreCase);

    private GeneratorRegistry(IEnumerable<ICodeGenerator> generators)
    {
        foreach (var g in generators) Register(g);
    }

    /// <summary>A registry pre-populated with every built-in generator.</summary>
    public static GeneratorRegistry CreateDefault() => new(new ICodeGenerator[]
    {
        new CSharpBindingGenerator(),
        new FSharpBindingGenerator(),
        new MarkdownDocGenerator(),
    });

    public void Register(ICodeGenerator generator) => _generators[generator.Name] = generator;

    public IReadOnlyCollection<string> Names => _generators.Keys.ToArray();

    public bool TryGet(string name, out ICodeGenerator generator) =>
        _generators.TryGetValue(name, out generator!);

    public ICodeGenerator Get(string name) =>
        TryGet(name, out var g)
            ? g
            : throw new KeyNotFoundException(
                $"No generator named '{name}'. Available: {string.Join(", ", Names)}.");
}

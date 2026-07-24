using TypeScript.NET.Bundler;
using TypeScript.NET.CodeGeneration;
using TypeScript.NET.Core;
using TypeScript.NET.IR;
using TypeScript.NET.Plugins;

namespace TypeScript.NET.Compiler;

/// <summary>
/// End-to-end façade over the pipeline: bundle → parse → transpile → generate. This is the entry
/// point most callers (including the CLI) use.
/// </summary>
public sealed class TypeScriptCompiler
{
    private readonly TypeScriptBundler _bundler = new();
    private readonly GeneratorRegistry _generators;

    public TypeScriptCompiler(GeneratorRegistry? generators = null) =>
        _generators = generators ?? GeneratorRegistry.CreateDefault();

    /// <summary>The names of the code generators available to <see cref="Generate"/>.</summary>
    public IReadOnlyCollection<string> Generators => _generators.Names;

    /// <summary>Parses a single source string into the intermediate representation.</summary>
    public TsModule Parse(string source, string moduleName) =>
        TypeScriptParser.Parse(source, moduleName);

    /// <summary>Bundles and parses one or more files into a single module.</summary>
    public TsModule ParseFiles(IReadOnlyList<string> paths, string moduleName)
    {
        string source = paths.Count == 1
            ? File.ReadAllText(paths[0])
            : _bundler.BundleFiles(paths);
        return TypeScriptParser.Parse(source, moduleName);
    }

    /// <summary>Runs the named generator over an already-parsed module.</summary>
    public string Generate(TsModule module, string generatorName, GeneratorOptions? options = null) =>
        _generators.Get(generatorName).Generate(module, options ?? GeneratorOptions.Default);

    /// <summary>Compiles files straight to generated output in one call.</summary>
    public CompilationResult Compile(CompilationRequest request)
    {
        var module = ParseFiles(request.InputFiles, request.ModuleName);
        var generator = _generators.Get(request.Generator);
        string output = generator.Generate(module, new GeneratorOptions(request.Namespace));
        return new CompilationResult(module, output, generator.FileExtension);
    }
}

/// <summary>Inputs for a one-shot <see cref="TypeScriptCompiler.Compile"/> call.</summary>
public sealed record CompilationRequest(
    IReadOnlyList<string> InputFiles,
    string ModuleName,
    string Generator = "csharp",
    string Namespace = "TypeScript.NET.Generated");

/// <summary>Result of a compilation: the parsed module, the generated text, and its file extension.</summary>
public sealed record CompilationResult(TsModule Module, string Output, string FileExtension);

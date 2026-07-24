using TypeScript.NET.Compiler;
using Xunit;

namespace TypeScript.NET.Tests.Integration;

public class CompilerPipelineTests
{
    private const string Source = "export function add(a: number, b: number): number { return a + b; }";

    [Fact]
    public void Compiles_to_csharp()
    {
        var result = new TypeScriptCompiler().Compile(
            new CompilationRequest(WriteTemp(Source), "Calc", "csharp", "Demo"));
        Assert.Equal("cs", result.FileExtension);
        Assert.Contains("public double Add(double a, double b)", result.Output);
        Assert.Single(result.Module.Functions);
    }

    [Fact]
    public void Compiles_to_fsharp_and_markdown()
    {
        var compiler = new TypeScriptCompiler();
        var files = WriteTemp(Source);

        var fs = compiler.Compile(new CompilationRequest(files, "Calc", "fsharp"));
        Assert.Equal("fs", fs.FileExtension);
        Assert.Contains("member _.Add", fs.Output);

        var md = compiler.Compile(new CompilationRequest(files, "Calc", "markdown"));
        Assert.Equal("md", md.FileExtension);
        Assert.Contains("# Calc API", md.Output);
    }

    [Fact]
    public void Bundles_multiple_files_into_one_module()
    {
        var files = new List<string>
        {
            WriteTempFile("import { b } from './b';\nexport function a(): number { return 1; }"),
            WriteTempFile("export function b(): number { return 2; }"),
        };
        var module = new TypeScriptCompiler().ParseFiles(files, "Combined");
        Assert.Equal(2, module.Functions.Count);
        Assert.DoesNotContain("import", module.JavaScript);
    }

    [Fact]
    public void Lists_available_generators()
    {
        var generators = new TypeScriptCompiler().Generators;
        Assert.Contains("csharp", generators);
        Assert.Contains("fsharp", generators);
        Assert.Contains("markdown", generators);
    }

    private static List<string> WriteTemp(string source) => new() { WriteTempFile(source) };

    private static string WriteTempFile(string source)
    {
        string path = Path.Combine(Path.GetTempPath(), $"tsnet-test-{Guid.NewGuid():N}.ts");
        File.WriteAllText(path, source);
        return path;
    }
}

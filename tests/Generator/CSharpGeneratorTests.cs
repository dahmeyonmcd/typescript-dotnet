using TypeScript.NET.CodeGeneration;
using TypeScript.NET.Core;
using TypeScript.NET.Generator.CSharp;
using Xunit;

namespace TypeScript.NET.Tests.Generator;

public class CSharpGeneratorTests
{
    private static string Generate(string ts, string name = "Sample")
    {
        var module = TypeScriptParser.Parse(ts, name);
        return new CSharpBindingGenerator().Generate(module, new GeneratorOptions("Demo"));
    }

    [Fact]
    public void Emits_class_in_requested_namespace()
    {
        var code = Generate("export function add(a: number, b: number): number { return a + b; }");
        Assert.Contains("namespace Demo;", code);
        Assert.Contains("public sealed class Sample", code);
    }

    [Fact]
    public void Maps_number_to_double_and_pascal_cases_method()
    {
        var code = Generate("export function add(a: number, b: number): number { return a + b; }");
        Assert.Contains("public double Add(double a, double b)", code);
        Assert.Contains("_runtime.Invoke<double>(\"add\", a, b)", code);
    }

    [Fact]
    public void Void_functions_use_non_generic_invoke()
    {
        var code = Generate("export function log(msg: string): void {}");
        Assert.Contains("public void Log(string msg)", code);
        Assert.Contains("_runtime.Invoke(\"log\", msg)", code);
    }

    [Fact]
    public void Maps_array_return_type()
    {
        var code = Generate("export function range(n: number): number[] { return []; }");
        Assert.Contains("public double[] Range(double n)", code);
    }

    [Fact]
    public void Embeds_transpiled_source()
    {
        var code = Generate("export function add(a: number, b: number): number { return a + b; }");
        Assert.Contains("private const string ModuleSource", code);
        Assert.Contains("function add(a, b)", code);
    }

    [Fact]
    public void Reports_metadata()
    {
        var gen = new CSharpBindingGenerator();
        Assert.Equal("csharp", gen.Name);
        Assert.Equal("cs", gen.FileExtension);
    }
}

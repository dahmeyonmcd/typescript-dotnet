using TypeScript.NET.CodeGeneration;
using TypeScript.NET.Core;
using TypeScript.NET.Generator.Markdown;
using Xunit;

namespace TypeScript.NET.Tests.Generator;

public class MarkdownGeneratorTests
{
    private static string Generate(string ts, string name = "Sample")
    {
        var module = TypeScriptParser.Parse(ts, name);
        return new MarkdownDocGenerator().Generate(module, GeneratorOptions.Default);
    }

    [Fact]
    public void Emits_heading_and_signature()
    {
        var code = Generate("export function add(a: number, b: number): number { return a + b; }");
        Assert.Contains("# Sample API", code);
        Assert.Contains("## add", code);
        Assert.Contains("function add(a: number, b: number): number", code);
    }

    [Fact]
    public void Documents_parameters_and_return()
    {
        var code = Generate("export function greet(name: string): string { return name; }");
        Assert.Contains("- `name`: `string`", code);
        Assert.Contains("**Returns**: `string`", code);
    }

    [Fact]
    public void Reports_metadata()
    {
        var gen = new MarkdownDocGenerator();
        Assert.Equal("markdown", gen.Name);
        Assert.Equal("md", gen.FileExtension);
    }
}

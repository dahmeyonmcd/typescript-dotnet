using System.Linq;
using TypeScript.NET.Core;
using TypeScript.NET.IR;
using Xunit;

namespace TypeScript.NET.Tests.Unit;

public class ParserTests
{
    [Fact]
    public void Extracts_exported_functions_only()
    {
        var source = """
            export function add(a: number, b: number): number { return a + b; }
            function helper(): void {}
            export function greet(name: string): string { return name; }
            """;
        var module = TypeScriptParser.Parse(source, "Sample");

        Assert.Equal(2, module.Functions.Count);
        Assert.Equal(new[] { "add", "greet" }, module.Functions.Select(f => f.Name).ToArray());
    }

    [Fact]
    public void Captures_parameter_names_and_types()
    {
        var module = TypeScriptParser.Parse("export function add(a: number, b: number): number { return a + b; }", "S");
        var fn = Assert.Single(module.Functions);

        Assert.Equal("add", fn.Name);
        Assert.Equal(2, fn.Parameters.Count);
        Assert.Equal("a", fn.Parameters[0].Name);
        Assert.Equal("number", fn.Parameters[0].Type.Name);
        Assert.Equal("number", fn.ReturnType.Name);
    }

    [Fact]
    public void Defaults_missing_return_type_to_void()
    {
        var module = TypeScriptParser.Parse("export function noop() {}", "S");
        var fn = Assert.Single(module.Functions);
        Assert.Equal("void", fn.ReturnType.Name);
    }

    [Fact]
    public void Recognizes_array_parameter_types()
    {
        var module = TypeScriptParser.Parse("export function sum(values: number[]): number { return 0; }", "S");
        var fn = Assert.Single(module.Functions);
        Assert.True(fn.Parameters[0].Type.IsArray);
        Assert.Equal("number", fn.Parameters[0].Type.Name);
    }

    [Fact]
    public void Strips_optional_marker_from_parameter_name()
    {
        var module = TypeScriptParser.Parse("export function f(a?: number) { return a; }", "S");
        var fn = Assert.Single(module.Functions);
        Assert.Equal("a", fn.Parameters[0].Name);
    }
}

using TypeScript.NET.Core;
using Xunit;

namespace TypeScript.NET.Tests.Unit;

public class TranspilerTests
{
    [Fact]
    public void Strips_parameter_and_return_types()
    {
        var js = TypeScriptTranspiler.ToJavaScript("export function add(a: number, b: number): number { return a + b; }");
        Assert.DoesNotContain(": number", js);
        Assert.DoesNotContain("export", js);
        Assert.Contains("function add(a, b)", js);
    }

    [Fact]
    public void Strips_typed_local_declarations()
    {
        var js = TypeScriptTranspiler.ToJavaScript("function f() { let total: number = 0; return total; }");
        Assert.Contains("let total = 0", js);
        Assert.DoesNotContain(": number", js);
    }

    [Fact]
    public void Preserves_object_literals()
    {
        var js = TypeScriptTranspiler.ToJavaScript("function f() { return { a: 1, b: 2 }; }");
        Assert.Contains("{ a: 1, b: 2 }", js);
    }

    [Fact]
    public void Preserves_ternary_expressions()
    {
        var js = TypeScriptTranspiler.ToJavaScript("function f(x) { return x > 0 ? 1 : 2; }");
        Assert.Contains("x > 0 ? 1 : 2", js);
    }

    [Fact]
    public void Preserves_colons_inside_strings_and_templates()
    {
        var js = TypeScriptTranspiler.ToJavaScript("function f(name: string): string { return `Hello: ${name}`; }");
        Assert.Contains("`Hello: ${name}`", js);
        Assert.Contains("function f(name)", js);
    }

    [Fact]
    public void Erases_interface_and_type_declarations()
    {
        var source = """
            interface Point { x: number; y: number; }
            type Id = string;
            export function origin(): number { return 0; }
            """;
        var js = TypeScriptTranspiler.ToJavaScript(source);
        Assert.DoesNotContain("interface", js);
        Assert.DoesNotContain("type Id", js);
        Assert.Contains("function origin()", js);
    }

    [Fact]
    public void Strips_optional_parameter_markers()
    {
        var js = TypeScriptTranspiler.ToJavaScript("export function f(a: number, b?: number) { return a; }");
        Assert.Contains("function f(a, b)", js);
        Assert.DoesNotContain("?", js);
    }

    [Fact]
    public void Keeps_default_parameter_values()
    {
        var js = TypeScriptTranspiler.ToJavaScript("export function f(a: number = 5) { return a; }");
        Assert.Contains("a = 5", js);
        Assert.DoesNotContain(": number", js);
    }

    [Fact]
    public void Handles_array_types()
    {
        var js = TypeScriptTranspiler.ToJavaScript("export function f(xs: number[]): number { return xs.length; }");
        Assert.Contains("function f(xs)", js);
        Assert.DoesNotContain("number[]", js);
    }
}

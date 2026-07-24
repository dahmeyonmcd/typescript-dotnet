using TypeScript.NET.CodeGeneration;
using TypeScript.NET.Core;
using TypeScript.NET.Generator.FSharp;
using Xunit;

namespace TypeScript.NET.Tests.Generator;

public class FSharpGeneratorTests
{
    private static string Generate(string ts, string name = "Sample")
    {
        var module = TypeScriptParser.Parse(ts, name);
        return new FSharpBindingGenerator().Generate(module, new GeneratorOptions("Demo"));
    }

    [Fact]
    public void Emits_namespace_and_type()
    {
        var code = Generate("export function add(a: number, b: number): number { return a + b; }");
        Assert.Contains("namespace Demo", code);
        Assert.Contains("type Sample(runtime: IJsRuntime) =", code);
    }

    [Fact]
    public void Maps_number_to_float()
    {
        var code = Generate("export function add(a: number, b: number): number { return a + b; }");
        Assert.Contains("member _.Add(a: float, b: float) : float =", code);
        Assert.Contains("runtime.Invoke<float>(\"add\", [| box a; box b |])", code);
    }

    [Fact]
    public void Void_maps_to_unit_and_ignores_result()
    {
        var code = Generate("export function log(msg: string): void {}");
        Assert.Contains("member _.Log(msg: string) : unit =", code);
        Assert.Contains("|> ignore", code);
    }

    [Fact]
    public void Reports_metadata()
    {
        var gen = new FSharpBindingGenerator();
        Assert.Equal("fsharp", gen.Name);
        Assert.Equal("fs", gen.FileExtension);
    }
}

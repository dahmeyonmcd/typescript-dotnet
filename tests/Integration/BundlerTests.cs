using TypeScript.NET.Bundler;
using Xunit;

namespace TypeScript.NET.Tests.Integration;

public class BundlerTests
{
    [Fact]
    public void Concatenates_sources_and_strips_imports()
    {
        var bundler = new TypeScriptBundler();
        var bundle = bundler.Bundle(new[]
        {
            "import { b } from './b';\nexport function a() { return b(); }",
            "export function b() { return 2; }",
        });

        Assert.DoesNotContain("import", bundle);
        Assert.Contains("export function a()", bundle);
        Assert.Contains("export function b()", bundle);
    }

    [Fact]
    public void Rejects_empty_input()
    {
        Assert.Throws<ArgumentException>(() => new TypeScriptBundler().BundleFiles(Array.Empty<string>()));
    }
}

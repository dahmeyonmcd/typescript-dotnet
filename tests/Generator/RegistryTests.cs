using TypeScript.NET.Plugins;
using Xunit;

namespace TypeScript.NET.Tests.Generator;

public class RegistryTests
{
    [Fact]
    public void Default_registry_contains_builtin_generators()
    {
        var registry = GeneratorRegistry.CreateDefault();
        Assert.Contains("csharp", registry.Names);
        Assert.Contains("fsharp", registry.Names);
        Assert.Contains("markdown", registry.Names);
    }

    [Fact]
    public void Resolves_generator_by_name_case_insensitively()
    {
        var registry = GeneratorRegistry.CreateDefault();
        Assert.Equal("csharp", registry.Get("CSharp").Name);
    }

    [Fact]
    public void Throws_for_unknown_generator()
    {
        var registry = GeneratorRegistry.CreateDefault();
        Assert.Throws<KeyNotFoundException>(() => registry.Get("ruby"));
    }
}

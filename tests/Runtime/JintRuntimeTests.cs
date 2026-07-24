using TypeScript.NET.Runtime.Jint;
using Xunit;

namespace TypeScript.NET.Tests.Runtime;

public class JintRuntimeTests
{
    private static JintJsRuntime Load()
    {
        var runtime = new JintJsRuntime();
        runtime.LoadModule(Calculator.JavaScript);
        return runtime;
    }

    [Fact]
    public void Adds_numbers()
    {
        using var rt = Load();
        Assert.Equal(5d, rt.Invoke<double>("add", 2d, 3d));
    }

    [Fact]
    public void Sums_an_array()
    {
        using var rt = Load();
        Assert.Equal(6d, rt.Invoke<double>("sum", new object[] { new object[] { 1d, 2d, 3d } }));
    }

    [Fact]
    public void Returns_strings_and_booleans()
    {
        using var rt = Load();
        Assert.Equal("Hello, world!", rt.Invoke<string>("greet", "world"));
        Assert.True(rt.Invoke<bool>("isEven", 4d));
        Assert.False(rt.Invoke<bool>("isEven", 5d));
    }

    [Fact]
    public void Propagates_errors()
    {
        using var rt = Load();
        Assert.ThrowsAny<Exception>(() => rt.Invoke<double>("divide", 1d, 0d));
    }
}

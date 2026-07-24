using TypeScript.NET.Runtime;
using TypeScript.NET.Runtime.Node;
using Xunit;

namespace TypeScript.NET.Tests.Runtime;

public class NodeRuntimeTests
{
    private static NodeJsRuntime? TryLoad()
    {
        if (!NodeJsRuntime.IsAvailable) return null;
        var runtime = new NodeJsRuntime();
        runtime.LoadModule(Calculator.JavaScript);
        return runtime;
    }

    [Fact]
    public void Adds_numbers()
    {
        using var rt = TryLoad();
        if (rt is null) return; // Node.js not installed on this host.
        Assert.Equal(5d, rt.Invoke<double>("add", 2d, 3d));
    }

    [Fact]
    public void Sums_an_array_and_returns_strings()
    {
        using var rt = TryLoad();
        if (rt is null) return;
        Assert.Equal(6d, rt.Invoke<double>("sum", new object[] { new[] { 1, 2, 3 } }));
        Assert.Equal("Hello, world!", rt.Invoke<string>("greet", "world"));
    }

    [Fact]
    public void Propagates_javascript_errors()
    {
        using var rt = TryLoad();
        if (rt is null) return;
        Assert.Throws<JsRuntimeException>(() => rt.Invoke<double>("divide", 1d, 0d));
    }
}

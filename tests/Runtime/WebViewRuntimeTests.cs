using Jint;
using TypeScript.NET.Runtime;
using TypeScript.NET.Runtime.WebView;
using Xunit;

namespace TypeScript.NET.Tests.Runtime;

public class WebViewRuntimeTests
{
    /// <summary>
    /// A stand-in for a real OS web view: a single persistent JavaScript context. It stands in for
    /// WebView2 / WKWebView so the bridge and marshaling can be tested without a UI.
    /// </summary>
    private sealed class FakeWebViewBridge : IWebViewBridge
    {
        private readonly Engine _engine = new();

        public string Evaluate(string script)
        {
            var value = _engine.Evaluate(script);
            return value.IsString() ? value.AsString() : value.ToString();
        }
    }

    private static WebViewJsRuntime Load()
    {
        var runtime = new WebViewJsRuntime(new FakeWebViewBridge());
        runtime.LoadModule(Calculator.JavaScript);
        return runtime;
    }

    [Fact]
    public void Adds_numbers_across_the_bridge()
    {
        using var rt = Load();
        Assert.Equal(5d, rt.Invoke<double>("add", 2d, 3d));
    }

    [Fact]
    public void Keeps_module_loaded_between_calls()
    {
        using var rt = Load();
        Assert.Equal("Hello, world!", rt.Invoke<string>("greet", "world"));
        Assert.Equal(6d, rt.Invoke<double>("sum", new object[] { new[] { 1, 2, 3 } }));
        Assert.True(rt.Invoke<bool>("isEven", 4d));
    }

    [Fact]
    public void Propagates_javascript_errors()
    {
        using var rt = Load();
        Assert.Throws<JsRuntimeException>(() => rt.Invoke<double>("divide", 1d, 0d));
    }
}

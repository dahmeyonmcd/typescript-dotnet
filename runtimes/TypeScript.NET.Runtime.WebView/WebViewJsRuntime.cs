using System.Text.Json;
using TypeScript.NET.Abstractions;
using TypeScript.NET.Runtime;

namespace TypeScript.NET.Runtime.WebView;

/// <summary>
/// An <see cref="IJsRuntime"/> that runs the module inside an OS web view via an
/// <see cref="IWebViewBridge"/>. The generated binding is unaware of the hosting details: the same
/// library that runs on Jint or Node also runs in a WebView2 / WKWebView app by supplying a bridge.
/// </summary>
public sealed class WebViewJsRuntime : IJsRuntime
{
    private readonly IWebViewBridge _bridge;

    public WebViewJsRuntime(IWebViewBridge bridge) =>
        _bridge = bridge ?? throw new ArgumentNullException(nameof(bridge));

    public void LoadModule(string javaScript) => _bridge.Evaluate(javaScript);

    public object? Invoke(string functionName, params object?[] args) =>
        JsonConversion.ToClrObject(InvokeRaw(functionName, args));

    public T Invoke<T>(string functionName, params object?[] args) =>
        JsonConversion.Deserialize<T>(InvokeRaw(functionName, args));

    private string InvokeRaw(string functionName, object?[] args)
    {
        string argsJson = JsonConversion.SerializeArguments(args);
        string script =
            "(function(){try{" +
            $"var __a={argsJson};" +
            $"var __r=({functionName}).apply(null,__a);" +
            "return JSON.stringify({ok:true,value:__r===undefined?null:__r});" +
            "}catch(e){return JSON.stringify({ok:false,error:String(e&&e.message?e.message:e)});}})()";

        string response = _bridge.Evaluate(script);
        using var doc = JsonDocument.Parse(response);
        var root = doc.RootElement;
        if (!root.GetProperty("ok").GetBoolean())
            throw new JsRuntimeException(root.GetProperty("error").GetString() ?? "Unknown JavaScript error.");
        return root.GetProperty("value").GetRawText();
    }

    public void Dispose() { /* the host owns the web view lifecycle */ }
}

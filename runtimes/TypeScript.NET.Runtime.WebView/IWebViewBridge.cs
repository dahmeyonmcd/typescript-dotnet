namespace TypeScript.NET.Runtime.WebView;

/// <summary>
/// Host-supplied bridge to a live JavaScript context inside an OS web view. Implementations wrap
/// a platform control — WebView2 (<c>CoreWebView2.ExecuteScriptAsync</c>) on Windows, WKWebView
/// (<c>evaluateJavaScript</c>) on macOS/iOS, or Android's <c>WebView.evaluateJavascript</c>.
///
/// The context must be <b>stateful</b>: functions declared by one <see cref="Evaluate"/> call
/// remain callable by later calls, which is how <see cref="WebViewJsRuntime"/> keeps a module
/// loaded across invocations.
/// </summary>
public interface IWebViewBridge
{
    /// <summary>
    /// Evaluates <paramref name="script"/> in the web view's global scope and returns the script's
    /// result as a raw string. Adapters must unwrap any transport-level JSON-string encoding the
    /// platform applies (e.g. WebView2 returns results JSON-encoded) so the returned value is the
    /// literal string the script produced.
    /// </summary>
    string Evaluate(string script);
}

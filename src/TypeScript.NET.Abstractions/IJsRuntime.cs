namespace TypeScript.NET.Abstractions;

/// <summary>
/// A pluggable JavaScript execution engine. Generated .NET bindings depend only on
/// this abstraction, so the same generated library can run on any registered runtime
/// (Jint, Node, WebView, ...).
/// </summary>
public interface IJsRuntime : IDisposable
{
    /// <summary>Evaluates a JavaScript module, making its declarations available for later calls.</summary>
    void LoadModule(string javaScript);

    /// <summary>Invokes a top-level JavaScript function and converts the result to <typeparamref name="T"/>.</summary>
    T Invoke<T>(string functionName, params object?[] args);

    /// <summary>Invokes a top-level JavaScript function, returning the raw (host-typed) result.</summary>
    object? Invoke(string functionName, params object?[] args);
}

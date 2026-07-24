namespace TypeScript.NET.Runtime;

/// <summary>Thrown when a JavaScript runtime reports an error while executing a module or call.</summary>
public sealed class JsRuntimeException : Exception
{
    public JsRuntimeException(string message) : base(message) { }
    public JsRuntimeException(string message, Exception inner) : base(message, inner) { }
}

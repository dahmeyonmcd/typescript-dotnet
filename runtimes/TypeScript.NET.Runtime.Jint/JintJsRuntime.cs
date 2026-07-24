using Jint;
using Jint.Native;
using TypeScript.NET.Abstractions;

namespace TypeScript.NET.Runtime.Jint;

/// <summary>
/// An <see cref="IJsRuntime"/> backed by the in-process <c>Jint</c> JavaScript engine.
/// Requires no Node.js install and runs anywhere .NET runs, which makes it the default
/// runtime for generated libraries.
/// </summary>
public sealed class JintJsRuntime : IJsRuntime
{
    private readonly Engine _engine;

    public JintJsRuntime()
    {
        _engine = new Engine(options => options
            .LimitRecursion(64)
            .MaxStatements(100_000));
    }

    public void LoadModule(string javaScript) => _engine.Execute(javaScript);

    public object? Invoke(string functionName, params object?[] args)
    {
        var result = _engine.Invoke(functionName, args ?? Array.Empty<object?>());
        return result.IsUndefined() || result.IsNull() ? null : result.ToObject();
    }

    public T Invoke<T>(string functionName, params object?[] args)
    {
        var result = _engine.Invoke(functionName, args ?? Array.Empty<object?>());
        return Convert<T>(result);
    }

    private T Convert<T>(JsValue value)
    {
        if (value.IsUndefined() || value.IsNull())
        {
            return default!;
        }

        object? clr = value.ToObject();
        if (clr is null) return default!;

        Type target = typeof(T);
        Type? underlying = Nullable.GetUnderlyingType(target);
        target = underlying ?? target;

        if (target.IsInstanceOfType(clr))
        {
            return (T)clr;
        }

        // Jint hands back double/object[] for numbers and arrays; coerce to the requested CLR type.
        if (target.IsArray && clr is object[] array)
        {
            Type element = target.GetElementType()!;
            var converted = Array.CreateInstance(element, array.Length);
            for (int i = 0; i < array.Length; i++)
            {
                converted.SetValue(ChangeType(array[i], element), i);
            }
            return (T)(object)converted;
        }

        return (T)ChangeType(clr, target)!;
    }

    private static object? ChangeType(object? value, Type target)
    {
        if (value is null) return null;
        if (target.IsInstanceOfType(value)) return value;
        return System.Convert.ChangeType(value, target, System.Globalization.CultureInfo.InvariantCulture);
    }

    public void Dispose() => _engine.Dispose();
}

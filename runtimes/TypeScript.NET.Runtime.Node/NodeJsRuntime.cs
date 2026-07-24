using System.Diagnostics;
using System.Text;
using System.Text.Json;
using TypeScript.NET.Abstractions;
using TypeScript.NET.Runtime;

namespace TypeScript.NET.Runtime.Node;

/// <summary>
/// An <see cref="IJsRuntime"/> that executes modules in a real Node.js process. Useful when the
/// TypeScript relies on Node built-ins or npm-shaped globals that the in-process Jint engine does
/// not provide. Requires a <c>node</c> executable on the host.
/// </summary>
public sealed class NodeJsRuntime : IJsRuntime
{
    private readonly string _nodePath;
    private string? _scriptPath;

    public NodeJsRuntime(string? nodePath = null)
    {
        _nodePath = nodePath ?? ResolveNode()
            ?? throw new JsRuntimeException(
                "Could not find a 'node' executable. Install Node.js or pass its path to NodeJsRuntime.");
    }

    /// <summary>Returns true when a usable Node.js executable can be located.</summary>
    public static bool IsAvailable => ResolveNode() is not null;

    public void LoadModule(string javaScript)
    {
        Cleanup();
        _scriptPath = Path.Combine(Path.GetTempPath(), $"tsnet-{Guid.NewGuid():N}.js");
        File.WriteAllText(_scriptPath, javaScript + Environment.NewLine + Harness);
    }

    public object? Invoke(string functionName, params object?[] args) =>
        JsonConversion.ToClrObject(InvokeRaw(functionName, args));

    public T Invoke<T>(string functionName, params object?[] args) =>
        JsonConversion.Deserialize<T>(InvokeRaw(functionName, args));

    private string InvokeRaw(string functionName, object?[] args)
    {
        if (_scriptPath is null)
            throw new JsRuntimeException("No module has been loaded. Call LoadModule first.");

        var input = JsonSerializer.Serialize(new
        {
            fn = functionName,
            args = args ?? Array.Empty<object?>(),
        });

        var psi = new ProcessStartInfo(_nodePath)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        psi.ArgumentList.Add(_scriptPath);
        psi.ArgumentList.Add(input);

        using var process = Process.Start(psi)
            ?? throw new JsRuntimeException($"Failed to start Node.js at '{_nodePath}'.");
        string stdout = process.StandardOutput.ReadToEnd();
        string stderr = process.StandardError.ReadToEnd();
        process.WaitForExit();

        if (process.ExitCode != 0)
            throw new JsRuntimeException($"Node.js exited with code {process.ExitCode}: {stderr.Trim()}");

        using var doc = JsonDocument.Parse(stdout);
        var root = doc.RootElement;
        if (!root.GetProperty("ok").GetBoolean())
            throw new JsRuntimeException(root.GetProperty("error").GetString() ?? "Unknown JavaScript error.");

        return root.GetProperty("value").GetRawText();
    }

    private static string? ResolveNode()
    {
        foreach (var candidate in Candidates())
        {
            try
            {
                var psi = new ProcessStartInfo(candidate, "--version")
                {
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                };
                using var p = Process.Start(psi);
                if (p is null) continue;
                p.WaitForExit(5000);
                if (p.HasExited && p.ExitCode == 0) return candidate;
            }
            catch
            {
                // Try the next candidate.
            }
        }
        return null;
    }

    private static IEnumerable<string> Candidates()
    {
        yield return "node";
        foreach (var path in new[]
                 {
                     "/opt/homebrew/bin/node",
                     "/opt/homebrew/opt/node@20/bin/node",
                     "/usr/local/bin/node",
                     "/usr/bin/node",
                 })
        {
            if (File.Exists(path)) yield return path;
        }
    }

    private void Cleanup()
    {
        if (_scriptPath is not null && File.Exists(_scriptPath))
        {
            try { File.Delete(_scriptPath); } catch { /* best effort */ }
        }
        _scriptPath = null;
    }

    public void Dispose() => Cleanup();

    // Reads {"fn","args"} from argv[2], invokes the named module function and prints {"ok","value"|"error"}.
    private const string Harness = """
        ;(function () {
          try {
            var __input = JSON.parse(process.argv[2]);
            var __fn = eval(__input.fn);
            if (typeof __fn !== 'function') { throw new Error("'" + __input.fn + "' is not a function"); }
            var __result = __fn.apply(null, __input.args || []);
            process.stdout.write(JSON.stringify({ ok: true, value: __result === undefined ? null : __result }));
          } catch (e) {
            process.stdout.write(JSON.stringify({ ok: false, error: String(e && e.message ? e.message : e) }));
          }
        })();
        """;
}

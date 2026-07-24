using TypeScript.NET.CodeGeneration;
using TypeScript.NET.IR;

namespace TypeScript.NET.Generator.Markdown;

/// <summary>Generates a Markdown API reference for a parsed TypeScript module.</summary>
public sealed class MarkdownDocGenerator : ICodeGenerator
{
    public string Name => "markdown";
    public string FileExtension => "md";

    public string Generate(TsModule module, GeneratorOptions options)
    {
        var cb = new CodeBuilder();
        cb.Line($"# {module.Name} API");
        cb.Line();
        cb.Line($"Generated reference for the `{module.Name}` module — {module.Functions.Count} exported function(s).");
        cb.Line();

        if (module.Functions.Count > 0)
        {
            cb.Line("| Function | Signature |");
            cb.Line("| -------- | --------- |");
            foreach (var fn in module.Functions)
            {
                cb.Line($"| [`{fn.Name}`](#{fn.Name.ToLowerInvariant()}) | `{Signature(fn)}` |");
            }
            cb.Line();
        }

        foreach (var fn in module.Functions)
        {
            cb.Line($"## {fn.Name}");
            cb.Line();
            cb.Line("```typescript");
            cb.Line(Signature(fn));
            cb.Line("```");
            cb.Line();
            if (fn.Parameters.Count > 0)
            {
                cb.Line("**Parameters**");
                cb.Line();
                foreach (var p in fn.Parameters)
                {
                    cb.Line($"- `{p.Name}`: `{p.Type}`");
                }
                cb.Line();
            }
            cb.Line($"**Returns**: `{fn.ReturnType}`");
            cb.Line();
        }

        return cb.ToString();
    }

    private static string Signature(TsFunction fn)
    {
        string parameters = string.Join(", ", fn.Parameters.Select(p => $"{p.Name}: {p.Type}"));
        return $"function {fn.Name}({parameters}): {fn.ReturnType}";
    }
}

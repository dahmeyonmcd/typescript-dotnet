using System.Text;
using TypeScript.NET.Core;

namespace TypeScript.NET.Bundler;

/// <summary>
/// Combines several TypeScript source files into a single module by stripping their cross-file
/// <c>import</c> statements and concatenating the results. Every exported function ends up in one
/// shared scope, ready for the parser and transpiler.
/// </summary>
public sealed class TypeScriptBundler
{
    /// <summary>Bundles raw source strings in the given order.</summary>
    public string Bundle(IReadOnlyList<string> sources)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < sources.Count; i++)
        {
            if (i > 0) sb.Append("\n\n");
            sb.Append(ImportStripper.Strip(sources[i]).TrimEnd());
            sb.Append('\n');
        }
        return sb.ToString();
    }

    /// <summary>Reads and bundles the given files.</summary>
    public string BundleFiles(IEnumerable<string> paths)
    {
        var list = paths.ToList();
        if (list.Count == 0) throw new ArgumentException("At least one file is required.", nameof(paths));
        return Bundle(list.Select(File.ReadAllText).ToList());
    }
}

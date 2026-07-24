using System.Text;

namespace TypeScript.NET.CodeGeneration;

/// <summary>A tiny indentation-aware text writer shared by the code generators.</summary>
public sealed class CodeBuilder
{
    private readonly StringBuilder _sb = new();
    private readonly string _indentUnit;
    private int _indent;

    public CodeBuilder(string indentUnit = "    ") => _indentUnit = indentUnit;

    public CodeBuilder Line(string text = "")
    {
        if (text.Length == 0)
        {
            _sb.Append('\n');
        }
        else
        {
            for (int i = 0; i < _indent; i++) _sb.Append(_indentUnit);
            _sb.Append(text).Append('\n');
        }
        return this;
    }

    /// <summary>Writes each line of a multi-line block at the current indentation.</summary>
    public CodeBuilder Lines(IEnumerable<string> lines)
    {
        foreach (var l in lines) Line(l);
        return this;
    }

    public CodeBuilder Indent() { _indent++; return this; }
    public CodeBuilder Outdent() { _indent = Math.Max(0, _indent - 1); return this; }

    /// <summary>Runs <paramref name="body"/> at one extra indentation level.</summary>
    public CodeBuilder Block(Action<CodeBuilder> body)
    {
        Indent();
        body(this);
        Outdent();
        return this;
    }

    public override string ToString() => _sb.ToString();
}

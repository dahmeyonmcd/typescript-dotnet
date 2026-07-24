using System.Text;

namespace TypeScript.NET.Core;

/// <summary>
/// Removes ECMAScript <c>import</c> statements from TypeScript source. When several modules are
/// merged into a single bundle their cross-file imports become redundant (every declaration shares
/// one scope), so the bundler strips them before concatenating.
/// </summary>
public static class ImportStripper
{
    public static string Strip(string source)
    {
        var tokens = Lexer.Tokenize(source);
        var sb = new StringBuilder(source.Length);

        for (int i = 0; i < tokens.Count; i++)
        {
            var t = tokens[i];
            if (t is { Kind: TokenKind.Word, Text: "import" } && AtStatementStart(tokens, i))
            {
                i = SkipStatement(tokens, i + 1);
                continue;
            }
            sb.Append(t.Text);
        }

        return sb.ToString();
    }

    private static bool AtStatementStart(List<Token> tokens, int i)
    {
        for (int j = i - 1; j >= 0; j--)
        {
            if (!tokens[j].IsSignificant) continue;
            return tokens[j].Text is ";" or "}" or "{";
        }
        return true; // start of file
    }

    // Consumes to the end of the import statement: a top-level ';' or a line break.
    private static int SkipStatement(List<Token> tokens, int i)
    {
        int depth = 0;
        for (; i < tokens.Count; i++)
        {
            var t = tokens[i];
            if (t.Kind == TokenKind.Whitespace && depth == 0 && t.Text.Contains('\n')) return i;
            if (t.Kind != TokenKind.Punct) continue;
            if (t.Text is "{" or "(" or "[") depth++;
            else if (t.Text is "}" or ")" or "]") depth = Math.Max(0, depth - 1);
            else if (t.Text == ";" && depth == 0) return i;
        }
        return tokens.Count - 1;
    }
}

using System.Text;

namespace TypeScript.NET.Core;

/// <summary>
/// Transpiles the supported TypeScript subset to runnable JavaScript by removing type
/// annotations, <c>interface</c> and <c>type</c> declarations, and <c>export</c> keywords.
///
/// Supported subset (documented in the README):
///   * top-level <c>function</c> declarations, including parameter and return types
///   * typed local declarations (<c>const</c>/<c>let</c>/<c>var x: T</c>)
///   * <c>interface</c> / <c>type</c> alias declarations (erased)
///
/// Type stripping only happens in these three grammatical positions, so object literals
/// (<c>{ a: 1 }</c>), ternaries (<c>c ? a : b</c>) and case labels are never touched.
/// </summary>
public static class TypeScriptTranspiler
{
    public static string ToJavaScript(string typeScript)
    {
        var tokens = Lexer.Tokenize(typeScript);
        var sb = new StringBuilder(typeScript.Length);
        int i = 0;

        while (i < tokens.Count)
        {
            var t = tokens[i];

            if (t is { Kind: TokenKind.Word, Text: "export" })
            {
                i++;
                // Drop a single following space so "export function" -> "function".
                if (i < tokens.Count && tokens[i].Kind == TokenKind.Whitespace) i++;
                continue;
            }

            if (t is { Kind: TokenKind.Word, Text: "interface" })
            {
                i = SkipInterface(tokens, i);
                continue;
            }

            if (t is { Kind: TokenKind.Word, Text: "type" } && IsTypeAlias(tokens, i))
            {
                i = SkipTypeAlias(tokens, i);
                continue;
            }

            if (t is { Kind: TokenKind.Punct, Text: "(" } && IsParamListOpen(tokens, i))
            {
                i = EmitParamList(tokens, i, sb);
                i = TryStripReturnType(tokens, i, sb);
                continue;
            }

            if (t is { Kind: TokenKind.Word, Text: "const" or "let" or "var" })
            {
                i = EmitDeclaration(tokens, i, sb);
                continue;
            }

            sb.Append(t.Text);
            i++;
        }

        return sb.ToString();
    }

    // ---- interface / type erasure ------------------------------------------------------

    private static int SkipInterface(List<Token> tokens, int i)
    {
        // Advance to the opening brace, then balance to its match.
        while (i < tokens.Count && tokens[i].Text != "{") i++;
        int depth = 0;
        while (i < tokens.Count)
        {
            var text = tokens[i].Text;
            if (tokens[i].Kind == TokenKind.Punct)
            {
                if (text == "{") depth++;
                else if (text == "}") { depth--; i++; if (depth == 0) break; continue; }
            }
            i++;
        }
        return SkipTrailingNewline(tokens, i);
    }

    private static bool IsTypeAlias(List<Token> tokens, int i)
    {
        // "type" is only an alias keyword when followed by <identifier> then '=' or '<'.
        int j = NextSignificant(tokens, i + 1);
        if (j >= tokens.Count || tokens[j].Kind != TokenKind.Word) return false;
        int k = NextSignificant(tokens, j + 1);
        return k < tokens.Count && tokens[k].Text is "=" or "<";
    }

    private static int SkipTypeAlias(List<Token> tokens, int i)
    {
        int depth = 0;
        while (i < tokens.Count)
        {
            var t = tokens[i];
            if (t.Kind == TokenKind.Punct)
            {
                if (t.Text is "{" or "[" or "(" or "<") depth++;
                else if (t.Text is "}" or "]" or ")" or ">") depth = Math.Max(0, depth - 1);
                else if (t.Text == ";" && depth == 0) { i++; break; }
            }
            i++;
        }
        return SkipTrailingNewline(tokens, i);
    }

    // ---- function parameter lists ------------------------------------------------------

    private static bool IsParamListOpen(List<Token> tokens, int i)
    {
        // A '(' opens a parameter list when it follows `function` or `function <name>`.
        int p = PrevSignificant(tokens, i - 1);
        if (p < 0) return false;
        if (tokens[p] is { Kind: TokenKind.Word, Text: "function" }) return true;
        if (tokens[p].Kind == TokenKind.Word)
        {
            int pp = PrevSignificant(tokens, p - 1);
            if (pp >= 0 && tokens[pp] is { Kind: TokenKind.Word, Text: "function" }) return true;
        }
        return false;
    }

    private static int EmitParamList(List<Token> tokens, int i, StringBuilder sb)
    {
        sb.Append(tokens[i].Text); // '('
        i++;
        int depth = 1;
        while (i < tokens.Count && depth > 0)
        {
            var t = tokens[i];
            if (t.Kind == TokenKind.Punct)
            {
                if (t.Text is "(" or "[" or "{") { depth++; sb.Append(t.Text); i++; continue; }
                if (t.Text is ")" or "]" or "}")
                {
                    depth--;
                    sb.Append(t.Text);
                    i++;
                    continue;
                }
                // Drop an optional-parameter marker that precedes a type annotation.
                if (t.Text == "?" && depth == 1)
                {
                    int n = NextSignificant(tokens, i + 1);
                    if (n < tokens.Count && tokens[n].Text == ":") { i++; continue; }
                }
                if (t.Text == ":" && depth == 1)
                {
                    i = SkipType(tokens, i + 1, stopAtTopLevel: static s => s is "," or ")" or "=");
                    if (i < tokens.Count && tokens[i].Text == "=") sb.Append(' '); // keep "a = 5"
                    continue;
                }
            }
            sb.Append(t.Text);
            i++;
        }
        return i;
    }

    private static int TryStripReturnType(List<Token> tokens, int i, StringBuilder sb)
    {
        int c = NextSignificant(tokens, i);
        if (c >= tokens.Count || tokens[c].Text != ":") return i;
        // Preserve the whitespace/comments between ')' and ':' , then drop ": ReturnType".
        for (; i < c; i++) sb.Append(tokens[i].Text);
        int end = SkipType(tokens, c + 1, stopAtTopLevel: static s => s is "{" or ";" or "=>");
        if (end < tokens.Count && tokens[end].Text == "{") sb.Append(' '); // keep "() {"
        return end;
    }

    // ---- variable declarations ---------------------------------------------------------

    private static int EmitDeclaration(List<Token> tokens, int i, StringBuilder sb)
    {
        sb.Append(tokens[i].Text); // const/let/var
        i++;
        // Emit whitespace/comments up to the binding target.
        while (i < tokens.Count && !tokens[i].IsSignificant) { sb.Append(tokens[i].Text); i++; }
        if (i >= tokens.Count) return i;

        // Emit the binding target: a plain identifier or a balanced destructuring pattern.
        if (tokens[i].Text is "{" or "[")
        {
            int depth = 0;
            do
            {
                var text = tokens[i].Text;
                if (tokens[i].Kind == TokenKind.Punct)
                {
                    if (text is "{" or "[") depth++;
                    else if (text is "}" or "]") depth--;
                }
                sb.Append(text);
                i++;
            } while (i < tokens.Count && depth > 0);
        }
        else
        {
            sb.Append(tokens[i].Text);
            i++;
        }

        int n = NextSignificant(tokens, i);
        if (n < tokens.Count && tokens[n].Text == ":")
        {
            for (; i < n; i++) sb.Append(tokens[i].Text); // keep spacing before ':'
            int end = SkipType(tokens, n + 1, stopAtTopLevel: static s => s is "=" or ";");
            if (end < tokens.Count && tokens[end].Text == "=") sb.Append(' '); // keep "total = 0"
            return end;
        }
        return i;
    }

    // ---- shared helpers ----------------------------------------------------------------

    /// <summary>Consumes (drops) a type expression until a top-level stopper token is reached.</summary>
    private static int SkipType(List<Token> tokens, int i, Func<string, bool> stopAtTopLevel)
    {
        int depth = 0;
        while (i < tokens.Count)
        {
            var t = tokens[i];
            if (t.Kind == TokenKind.Punct)
            {
                if (depth == 0 && stopAtTopLevel(t.Text)) break;
                if (t.Text is "(" or "[" or "{" or "<") depth++;
                else if (t.Text is ")" or "]" or "}" or ">") { if (depth == 0) break; depth--; }
            }
            i++;
        }
        return i;
    }

    private static int NextSignificant(List<Token> tokens, int i)
    {
        while (i < tokens.Count && !tokens[i].IsSignificant) i++;
        return i;
    }

    private static int PrevSignificant(List<Token> tokens, int i)
    {
        while (i >= 0 && !tokens[i].IsSignificant) i--;
        return i;
    }

    private static int SkipTrailingNewline(List<Token> tokens, int i)
    {
        if (i < tokens.Count && tokens[i].Kind == TokenKind.Whitespace)
        {
            // Collapse the blank line left behind by an erased declaration.
            if (tokens[i].Text.Contains('\n')) i++;
        }
        return i;
    }
}

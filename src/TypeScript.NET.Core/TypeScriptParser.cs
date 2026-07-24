using System.Text;
using TypeScript.NET.IR;

namespace TypeScript.NET.Core;

/// <summary>
/// Extracts the exported surface of a TypeScript module — its <c>export function</c>
/// declarations — into the intermediate representation used by the code generators.
/// </summary>
public static class TypeScriptParser
{
    public static TsModule Parse(string source, string moduleName)
    {
        var tokens = Lexer.Tokenize(source);
        var functions = new List<TsFunction>();

        for (int i = 0; i < tokens.Count; i++)
        {
            if (tokens[i] is not { Kind: TokenKind.Word, Text: "export" }) continue;

            int fn = NextSig(tokens, i + 1);
            if (fn >= tokens.Count || tokens[fn] is not { Kind: TokenKind.Word, Text: "function" }) continue;

            int name = NextSig(tokens, fn + 1);
            if (name >= tokens.Count || tokens[name].Kind != TokenKind.Word) continue;

            int open = NextSig(tokens, name + 1);
            if (open >= tokens.Count || tokens[open].Text != "(") continue;

            int close = MatchParen(tokens, open);
            if (close < 0) continue;

            var parameters = ParseParameters(tokens, open + 1, close);

            // Optional return type: ": <type>" before the function body '{'.
            var returnType = TsType.Void;
            int afterClose = NextSig(tokens, close + 1);
            if (afterClose < tokens.Count && tokens[afterClose].Text == ":")
            {
                int typeEnd = FindTopLevel(tokens, afterClose + 1, static s => s is "{" or ";");
                returnType = ParseType(Slice(tokens, afterClose + 1, typeEnd));
            }

            functions.Add(new TsFunction(tokens[name].Text, parameters, returnType));
        }

        var javaScript = TypeScriptTranspiler.ToJavaScript(source);
        return new TsModule(moduleName, functions, javaScript);
    }

    private static List<TsParameter> ParseParameters(List<Token> tokens, int start, int end)
    {
        var result = new List<TsParameter>();
        int i = start;
        while (i < end)
        {
            // Parameter name.
            int nameIdx = NextSig(tokens, i);
            if (nameIdx >= end) break;
            string name = tokens[nameIdx].Text.TrimEnd('?');

            // Optional "?" then type annotation.
            int j = NextSig(tokens, nameIdx + 1);
            var type = TsType.Any;
            if (j < end && tokens[j].Text == "?") j = NextSig(tokens, j + 1);
            if (j < end && tokens[j].Text == ":")
            {
                int typeEnd = FindTopLevel(tokens, j + 1, static s => s is "," or "=", end);
                type = ParseType(Slice(tokens, j + 1, typeEnd));
                i = typeEnd;
            }
            else
            {
                i = j;
            }

            result.Add(new TsParameter(name, type));

            // Advance past the separating comma (skipping any default value).
            int comma = FindTopLevel(tokens, i, static s => s == ",", end);
            i = comma < end ? comma + 1 : end;
        }
        return result;
    }

    private static TsType ParseType(string text)
    {
        text = text.Trim();
        if (text.Length == 0) return TsType.Any;
        bool isArray = false;
        if (text.EndsWith("[]", StringComparison.Ordinal))
        {
            isArray = true;
            text = text[..^2].Trim();
        }
        // Collapse "Array<T>" to element type + array flag.
        if (text.StartsWith("Array<", StringComparison.Ordinal) && text.EndsWith(">", StringComparison.Ordinal))
        {
            isArray = true;
            text = text[6..^1].Trim();
        }
        return new TsType(text, isArray);
    }

    private static string Slice(List<Token> tokens, int start, int end)
    {
        var sb = new StringBuilder();
        for (int i = start; i < end && i < tokens.Count; i++) sb.Append(tokens[i].Text);
        return sb.ToString();
    }

    private static int MatchParen(List<Token> tokens, int open)
    {
        int depth = 0;
        for (int i = open; i < tokens.Count; i++)
        {
            if (tokens[i].Kind != TokenKind.Punct) continue;
            if (tokens[i].Text == "(") depth++;
            else if (tokens[i].Text == ")") { depth--; if (depth == 0) return i; }
        }
        return -1;
    }

    private static int FindTopLevel(List<Token> tokens, int start, Func<string, bool> match, int end = int.MaxValue)
    {
        int depth = 0;
        int limit = Math.Min(end, tokens.Count);
        for (int i = start; i < limit; i++)
        {
            if (tokens[i].Kind != TokenKind.Punct) continue;
            var s = tokens[i].Text;
            if (depth == 0 && match(s)) return i;
            if (s is "(" or "[" or "{" or "<") depth++;
            else if (s is ")" or "]" or "}" or ">") depth = Math.Max(0, depth - 1);
        }
        return limit;
    }

    private static int NextSig(List<Token> tokens, int i)
    {
        while (i < tokens.Count && !tokens[i].IsSignificant) i++;
        return i;
    }
}

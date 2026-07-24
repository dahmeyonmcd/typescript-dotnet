using System.Text;

namespace TypeScript.NET.Core;

internal enum TokenKind
{
    Whitespace,
    LineComment,
    BlockComment,
    String,
    Template,
    Regex,
    Number,
    Word,
    Punct,
}

internal readonly record struct Token(TokenKind Kind, string Text)
{
    public bool IsSignificant => Kind is not (TokenKind.Whitespace or TokenKind.LineComment or TokenKind.BlockComment);
    public override string ToString() => Text;
}

/// <summary>
/// A small, tolerant lexer for the TypeScript subset supported by this generator. It keeps
/// strings, template literals, comments and regular expressions as opaque tokens so downstream
/// transformations never corrupt their contents.
/// </summary>
internal static class Lexer
{
    private static readonly string[] MultiCharPuncts =
    {
        "...", "===", "!==", "=>", "==", "!=", "<=", ">=", "&&", "||", "??", "?.", "**",
    };

    // Keywords after which a '/' begins a regex literal rather than a division operator.
    private static readonly HashSet<string> ExpressionKeywords = new()
    {
        "return", "typeof", "instanceof", "in", "of", "new", "delete", "void", "do", "else", "case", "yield", "await",
    };

    public static List<Token> Tokenize(string source)
    {
        var tokens = new List<Token>();
        int i = 0;
        int n = source.Length;
        Token? lastSignificant = null;

        void Add(Token t)
        {
            tokens.Add(t);
            if (t.IsSignificant) lastSignificant = t;
        }

        while (i < n)
        {
            char c = source[i];

            // Whitespace
            if (char.IsWhiteSpace(c))
            {
                int start = i;
                while (i < n && char.IsWhiteSpace(source[i])) i++;
                Add(new Token(TokenKind.Whitespace, source[start..i]));
                continue;
            }

            // Comments
            if (c == '/' && i + 1 < n && source[i + 1] == '/')
            {
                int start = i;
                while (i < n && source[i] != '\n') i++;
                Add(new Token(TokenKind.LineComment, source[start..i]));
                continue;
            }
            if (c == '/' && i + 1 < n && source[i + 1] == '*')
            {
                int start = i;
                i += 2;
                while (i < n && !(source[i] == '*' && i + 1 < n && source[i + 1] == '/')) i++;
                i = Math.Min(n, i + 2);
                Add(new Token(TokenKind.BlockComment, source[start..i]));
                continue;
            }

            // Regex literal (heuristic based on the previous significant token)
            if (c == '/' && RegexAllowed(lastSignificant))
            {
                int start = i;
                i++;
                bool inClass = false;
                while (i < n)
                {
                    char r = source[i];
                    if (r == '\\') { i += 2; continue; }
                    if (r == '[') inClass = true;
                    else if (r == ']') inClass = false;
                    else if (r == '/' && !inClass) { i++; break; }
                    else if (r == '\n') break;
                    i++;
                }
                while (i < n && char.IsLetter(source[i])) i++; // flags
                Add(new Token(TokenKind.Regex, source[start..i]));
                continue;
            }

            // Strings
            if (c is '"' or '\'')
            {
                int start = i;
                char quote = c;
                i++;
                while (i < n)
                {
                    if (source[i] == '\\') { i += 2; continue; }
                    if (source[i] == quote) { i++; break; }
                    i++;
                }
                Add(new Token(TokenKind.String, source[start..i]));
                continue;
            }

            // Template literals (nested ${...} tracked so embedded backticks/braces are safe)
            if (c == '`')
            {
                int start = i;
                i++;
                int braceDepth = 0;
                while (i < n)
                {
                    char t = source[i];
                    if (t == '\\') { i += 2; continue; }
                    if (braceDepth == 0 && t == '`') { i++; break; }
                    if (t == '$' && i + 1 < n && source[i + 1] == '{') { braceDepth++; i += 2; continue; }
                    if (braceDepth > 0 && t == '{') braceDepth++;
                    if (braceDepth > 0 && t == '}') braceDepth--;
                    i++;
                }
                Add(new Token(TokenKind.Template, source[start..i]));
                continue;
            }

            // Numbers
            if (char.IsDigit(c) || (c == '.' && i + 1 < n && char.IsDigit(source[i + 1])))
            {
                int start = i;
                while (i < n && (char.IsLetterOrDigit(source[i]) || source[i] is '.' or '_' or 'x' or 'X')) i++;
                Add(new Token(TokenKind.Number, source[start..i]));
                continue;
            }

            // Identifiers / keywords
            if (IsIdentStart(c))
            {
                int start = i;
                i++;
                while (i < n && IsIdentPart(source[i])) i++;
                Add(new Token(TokenKind.Word, source[start..i]));
                continue;
            }

            // Punctuators (prefer the longest known multi-character operator)
            string? multi = MatchMultiPunct(source, i);
            if (multi is not null)
            {
                Add(new Token(TokenKind.Punct, multi));
                i += multi.Length;
                continue;
            }

            Add(new Token(TokenKind.Punct, c.ToString()));
            i++;
        }

        return tokens;
    }

    private static string? MatchMultiPunct(string s, int i)
    {
        foreach (var op in MultiCharPuncts)
        {
            if (i + op.Length <= s.Length && s.AsSpan(i, op.Length).SequenceEqual(op)) return op;
        }
        return null;
    }

    private static bool RegexAllowed(Token? prev)
    {
        if (prev is null) return true;
        var t = prev.Value;
        if (t.Kind == TokenKind.Word) return ExpressionKeywords.Contains(t.Text);
        if (t.Kind == TokenKind.Punct) return t.Text is not (")" or "]" or "}");
        return false; // after a string/number/regex/template a '/' is division
    }

    private static bool IsIdentStart(char c) => char.IsLetter(c) || c is '_' or '$';
    private static bool IsIdentPart(char c) => char.IsLetterOrDigit(c) || c is '_' or '$';
}

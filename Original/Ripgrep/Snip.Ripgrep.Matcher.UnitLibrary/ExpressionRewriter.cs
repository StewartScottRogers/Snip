using System.Text;

namespace Snip.Ripgrep.Matcher;

/// <summary>
/// Rewrites a .NET expression so its anchors, <c>.</c> and Perl classes behave as ripgrep's do:
/// <c>^</c> and <c>$</c> at a <c>--crlf</c> or <c>--null-data</c> line terminator, <c>.</c> short of a
/// carriage return under <c>--crlf</c>, and <c>\w</c>, <c>\d</c>, <c>\s</c> and <c>\b</c> ASCII only
/// under <c>--no-unicode</c>. A negated Perl class inside a character class (<c>[\W]</c>) stays Unicode.
/// </summary>
internal sealed class ExpressionRewriter
{
    private const string Word = "[a-zA-Z0-9_]";
    private const string NotWord = "[^a-zA-Z0-9_]";

    private static readonly Dictionary<string, string> AsciiOutsideClass = new(StringComparer.Ordinal)
    {
        ["\\w"] = Word,
        ["\\W"] = NotWord,
        ["\\d"] = "[0-9]",
        ["\\D"] = "[^0-9]",
        ["\\s"] = "[\\t\\n\\v\\f\\r ]",
        ["\\S"] = "[^\\t\\n\\v\\f\\r ]",
        ["\\b"] = $"(?:(?<={Word})(?!{Word})|(?<!{Word})(?={Word}))",
        ["\\B"] = $"(?:(?<={Word})(?={Word})|(?<!{Word})(?!{Word}))",
    };

    private static readonly Dictionary<string, string> AsciiInsideClass = new(StringComparer.Ordinal)
    {
        ["\\w"] = "a-zA-Z0-9_",
        ["\\d"] = "0-9",
        ["\\s"] = "\\t\\n\\v\\f\\r ",
    };

    private readonly string lineStart;
    private readonly string lineEnd;
    private readonly string dot;
    private readonly bool ascii;

    /// <summary>Creates a rewriter for one set of options.</summary>
    /// <param name="terminator">The line terminator <c>^</c> and <c>$</c> see.</param>
    /// <param name="dotAll">Whether <c>.</c> matches a line terminator too.</param>
    /// <param name="ascii">Whether Perl classes and <c>\b</c> are ASCII only (<c>--no-unicode</c>).</param>
    public ExpressionRewriter(LineTerminator terminator, bool dotAll, bool ascii)
    {
        (lineStart, lineEnd) = terminator switch
        {
            LineTerminator.CarriageReturnLineFeed => ("(?<=\\A|[\\r\\n])(?!(?<=\\r)\\n)", "(?=\\z|[\\r\\n])(?!(?<=\\r)\\n)"),
            LineTerminator.Nul => ("(?<=\\A|\\x00)", "(?=\\z|\\x00)"),
            _ => ("^", "$"),
        };
        dot = terminator == LineTerminator.CarriageReturnLineFeed && !dotAll ? "[^\\r\\n]" : ".";
        this.ascii = ascii;
    }

    /// <summary>The expression rewritten.</summary>
    public string Rewrite(string expression)
    {
        StringBuilder output = new();
        int index = 0;
        while (index < expression.Length)
        {
            index = expression[index] == '['
                ? CopyClass(expression, index, output)
                : RewriteOutsideClass(expression, index, output);
        }

        return output.ToString();
    }

    private int RewriteOutsideClass(string expression, int index, StringBuilder output)
    {
        string token = ReadToken(expression, index);
        output.Append(token.Length == 2 ? Replace(token, AsciiOutsideClass) : RewriteCharacter(token[0]));
        return index + token.Length;
    }

    private string RewriteCharacter(char character) => character switch
    {
        '^' => lineStart,
        '$' => lineEnd,
        '.' => dot,
        _ => character.ToString(),
    };

    /// <summary>Copies the character class at <paramref name="open"/>, rewriting its Perl classes; returns the index after it.</summary>
    private int CopyClass(string expression, int open, StringBuilder output)
    {
        int index = ClassBodyStart(expression, open);
        output.Append(expression, open, index - open);
        while (index < expression.Length && expression[index] != ']')
        {
            string token = ReadToken(expression, index);
            output.Append(Replace(token, AsciiInsideClass));
            index += token.Length;
        }

        output.Append(index < expression.Length ? "]" : string.Empty);
        return index + 1;
    }

    /// <summary>The index of the first member of the class at <paramref name="open"/>, past a <c>^</c> and a <c>]</c> straight after <c>[</c> or <c>[^</c>, which is a member, not the class's end.</summary>
    private static int ClassBodyStart(string expression, int open)
    {
        int index = open + 1;
        index += CharAt(expression, index) == '^' ? 1 : 0;
        return index + (CharAt(expression, index) == ']' ? 1 : 0);
    }

    private string Replace(string token, Dictionary<string, string> asciiForms) =>
        ascii && asciiForms.TryGetValue(token, out string? replacement) ? replacement : token;

    /// <summary>The escape at <paramref name="index"/> (a backslash and the character after it), or the one character there.</summary>
    private static string ReadToken(string expression, int index) =>
        expression.Substring(index, expression[index] == '\\' ? Math.Min(2, expression.Length - index) : 1);

    private static char CharAt(string expression, int index) => index < expression.Length ? expression[index] : '\0';
}

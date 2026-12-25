using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Snip.Ripgrep.Matcher;

/// <summary>
/// Rewrites a .NET expression for <c>--no-unicode</c>: <c>\w</c>, <c>\d</c>, <c>\s</c> and <c>\b</c> are ASCII only, inside a character class
/// (<c>[\W]</c>) too, and a non-ASCII character outside a class is matched with its case kept, since ripgrep then folds case for ASCII
/// letters only.
/// </summary>
internal static class AsciiRewriter
{
    /// <summary>
    /// The two non-ASCII case partners of ASCII letters, the long s and the Kelvin sign, matched exactly: under
    /// <c>-i</c> .NET folds them into <c>s</c> and <c>k</c>, while ripgrep's <c>--no-unicode</c> folds ASCII only.
    /// </summary>
    private const string AsciiLetterPartners = "(?-i:[\\u017F\\u212A])";
    private const string Word = "[a-zA-Z0-9_]";

    private static readonly Dictionary<string, string> AsciiOutsideClass = new(StringComparer.Ordinal)
    {
        ["\\w"] = $"(?:(?!{AsciiLetterPartners}){Word})",
        ["\\W"] = $"(?:{AsciiLetterPartners}|[^a-zA-Z0-9_])",
        ["\\d"] = "[0-9]",
        ["\\D"] = "[^0-9]",
        ["\\s"] = "[\\t\\n\\v\\f\\r ]",
        ["\\S"] = "[^\\t\\n\\v\\f\\r ]",
        ["\\b"] = $"(?:(?<={Word})(?!{Word})|(?<!{Word})(?={Word}))",
        ["\\B"] = $"(?:(?<={Word})(?={Word})|(?<!{Word})(?!{Word}))",
    };

    /// <summary>
    /// The members a Perl class adds inside a character class. <c>[\W]</c> leaves out the long s and the Kelvin sign,
    /// which <c>-i</c> would otherwise fold into <c>s</c> and <c>k</c>.
    /// </summary>
    private static readonly Dictionary<string, string> AsciiInsideClass = new(StringComparer.Ordinal)
    {
        ["\\w"] = "a-zA-Z0-9_",
        ["\\d"] = "0-9",
        ["\\s"] = "\\t\\n\\v\\f\\r ",
        ["\\W"] = "\\x00-\\x2F\\x3A-\\x40\\x5B-\\x5E\\x60\\x7B-\\u017E\\u0180-\\u2129\\u212B-\\uFFFF",
        ["\\D"] = "\\x00-\\x2F\\x3A-\\uFFFF",
        ["\\S"] = "\\x00-\\x08\\x0E-\\x1F\\x21-\\uFFFF",
    };

    /// <summary>
    /// What is no literal although it holds letters: how a group opens, with its name, flags or condition, a comment, and
    /// the escapes that take a name or a control character.
    /// </summary>
    private static readonly Regex Syntax = new(
        @"\G(?:\(\?(?:\#[^)]*\)|\(\w+\)|[<'](?![=!])[^>']*[>']|[A-Za-z-]*[:)])|\\[pP]\{[^}]*\}|\\k[<'{][^>'}]*[>'}]|\\c.)",
        RegexOptions.CultureInvariant);

    /// <summary>A character written as its code: <c>\u</c> and four digits, or <c>\x</c> and two.</summary>
    private static readonly Regex CodePoint = new(@"\G\\(?:u(?<digits>[0-9A-Fa-f]{4})|x(?<digits>[0-9A-Fa-f]{2}))", RegexOptions.CultureInvariant);

    /// <summary>Rewrites an expression.</summary>
    /// <param name="expression">A valid .NET expression.</param>
    public static string Rewrite(string expression)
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

    private static int RewriteOutsideClass(string expression, int index, StringBuilder output)
    {
        Match syntax = Syntax.Match(expression, index);
        if (syntax.Success)
        {
            output.Append(syntax.Value);
            return index + syntax.Length;
        }

        Match codePoint = CodePoint.Match(expression, index);
        if (codePoint.Success)
        {
            output.Append(KeepCase(codePoint.Value, (char)int.Parse(codePoint.Groups["digits"].ValueSpan, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture)));
            return index + codePoint.Length;
        }

        string token = ReadToken(expression, index);
        string atom = token.Length == 2 ? Replace(token, AsciiOutsideClass) : token;
        output.Append(KeepCase(atom, token.Length == 2 && char.IsAscii(token[1]) ? '\\' : token[^1]));
        return index + token.Length;
    }

    /// <summary>
    /// A non-ASCII character (or its escape) wrapped so <c>-i</c> does not fold it, and an
    /// ASCII <c>k</c> or <c>s</c> held to ASCII input, since <c>-i</c> would fold in the Kelvin sign or the long s.
    /// </summary>
    /// <param name="atom">The atom as written.</param>
    /// <param name="character">The character it matches; a backslash for an escape that names no one letter.</param>
    private static string KeepCase(string atom, char character)
    {
        if (!char.IsAscii(character))
        {
            return "(?-i:" + atom + ")";
        }

        return "kKsS".Contains(character, StringComparison.Ordinal) ? $"(?:(?!{AsciiLetterPartners}){atom})" : atom;
    }

    /// <summary>Copies the character class at <paramref name="open"/>, rewriting its Perl classes; returns the index after it.</summary>
    private static int CopyClass(string expression, int open, StringBuilder output)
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

    private static string Replace(string token, Dictionary<string, string> asciiForms) =>
        asciiForms.TryGetValue(token, out string? replacement) ? replacement : token;

    /// <summary>The escape at <paramref name="index"/> (a backslash and the character after it), or the one character there.</summary>
    private static string ReadToken(string expression, int index) =>
        expression.Substring(index, expression[index] == '\\' ? Math.Min(2, expression.Length - index) : 1);

    private static char CharAt(string expression, int index) => index < expression.Length ? expression[index] : '\0';
}

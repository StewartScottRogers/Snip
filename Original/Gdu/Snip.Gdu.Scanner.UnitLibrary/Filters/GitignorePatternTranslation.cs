using System.Text;
using System.Text.RegularExpressions;
using Snip.Gdu.Scanner.Filters.GoRegex;

namespace Snip.Gdu.Scanner.Filters;

/// <summary>Turns one <c>.gitignore</c> line into the regular expression gdu matches a directory's whole path against (gdu's <c>TranslateGitignorePattern</c>).</summary>
internal static class GitignorePatternTranslation
{
    private const string Separator = @"[\\/]";
    private const string NotSeparator = @"[^\\/]";

    /// <summary>Translates one pattern.</summary>
    /// <param name="pattern">The trimmed line, neither blank, a comment nor negated.</param>
    /// <param name="scanRoots">The scan's absolute roots, which a leading <c>/</c> anchors the pattern at.</param>
    /// <returns>The regular expression, without anchors.</returns>
    /// <exception cref="ArgumentException">The pattern names nothing, matches every directory, or Go refuses it (a <see cref="GoRegexSyntaxException"/>, with Go's message).</exception>
    /// <exception cref="NotSupportedException">The pattern holds a Unicode script class, which Snip cannot match yet.</exception>
    public static string Translate(string pattern, IReadOnlyList<string> scanRoots)
    {
        (string body, bool rooted) = StripDecorations(pattern);
        if (body.Length == 0)
        {
            throw new ArgumentException("pattern has no name to match");
        }

        StringBuilder expression = new(Prefix(rooted, scanRoots));
        for (int index = 0; index < body.Length;)
        {
            index = WritePart(expression, body, index);
        }

        string translated = expression.ToString();
        Regex compiled = new(GoRegexTranslation.ToDotNet($"^(?:{translated})$"), RegexOptions.CultureInvariant);
        if (compiled.IsMatch("\x00\x01") || compiled.IsMatch("\x00\x01/\x02\x03"))
        {
            throw new ArgumentException("pattern matches every directory, which would hide the whole scan");
        }

        return translated;
    }

    /// <summary>Escapes every regular expression metacharacter as Go's <c>regexp.QuoteMeta</c> does.</summary>
    /// <param name="text">The literal text.</param>
    /// <returns>The escaped text.</returns>
    public static string QuoteMeta(string text)
    {
        StringBuilder quoted = new(text.Length);
        foreach (char character in text)
        {
            if (@"\.+*?()|[]{}^$".Contains(character, StringComparison.Ordinal))
            {
                quoted.Append('\\');
            }

            quoted.Append(character);
        }

        return quoted.ToString();
    }

    private static (string Body, bool Rooted) StripDecorations(string pattern)
    {
        string body = pattern.EndsWith('/') ? pattern[..^1] : pattern;
        bool rooted = body.StartsWith('/');
        body = rooted ? body[1..] : body;
        body = body.StartsWith("./", StringComparison.Ordinal) ? body[2..] : body;
        if (body.StartsWith("**/", StringComparison.Ordinal))
        {
            body = body[3..];
            rooted = false;
        }

        return (body.EndsWith("/**", StringComparison.Ordinal) ? body[..^3] : body, rooted);
    }

    private static string Prefix(bool rooted, IReadOnlyList<string> scanRoots)
    {
        if (!rooted)
        {
            return $"(?:.*{Separator})?";
        }

        return scanRoots.Count == 0
            ? string.Empty
            : $"(?:{string.Join('|', scanRoots.Select(root => QuoteMeta(root.TrimEnd('/', '\\'))))}){Separator}";
    }

    private static int WritePart(StringBuilder expression, string pattern, int index) => pattern[index] switch
    {
        '/' => WriteSeparator(expression, pattern, index),
        '*' => WriteStar(expression, pattern, index),
        '\\' => WriteEscape(expression, pattern, index),
        '[' => WriteClass(expression, pattern, index),
        char other => Append(expression, Single(other), index + 1),
    };

    private static string Single(char character) => character switch
    {
        '?' => NotSeparator,
        _ when @".+()|^${}]".Contains(character, StringComparison.Ordinal) => $"\\{character}",
        _ => character.ToString(),
    };

    private static int Append(StringBuilder expression, string text, int next)
    {
        expression.Append(text);
        return next;
    }

    private static int WriteSeparator(StringBuilder expression, string pattern, int index) =>
        string.CompareOrdinal(pattern, index, "/**/", 0, 4) == 0
            ? Append(expression, $"(?:{Separator}.*)?{Separator}", index + 4)
            : Append(expression, Separator, index + 1);

    private static int WriteStar(StringBuilder expression, string pattern, int index) =>
        index + 1 < pattern.Length && pattern[index + 1] == '*'
            ? Append(expression, ".*", index + 2)
            : Append(expression, NotSeparator + "*", index + 1);

    private static int WriteEscape(StringBuilder expression, string pattern, int index) =>
        index + 1 < pattern.Length
            ? Append(expression, QuoteMeta(pattern[index + 1].ToString()), index + 2)
            : Append(expression, @"\\", index + 1);

    private static int WriteClass(StringBuilder expression, string pattern, int index)
    {
        int end = ClassEnd(pattern, index);
        if (end >= pattern.Length)
        {
            return Append(expression, @"\[", index + 1);
        }

        string content = pattern[(index + 1)..end];
        content = content.StartsWith('!') ? "^" + content[1..] : content;
        return Append(expression, $"[{content}]", end + 1);
    }

    private static int ClassEnd(string pattern, int index)
    {
        int position = SkipOne(pattern, SkipOne(pattern, index + 1, "!^"), "]");
        while (position < pattern.Length && pattern[position] != ']')
        {
            position = SkipNamedClass(pattern, position);
        }

        return position;
    }

    private static int SkipOne(string pattern, int position, string characters) =>
        position < pattern.Length && characters.Contains(pattern[position], StringComparison.Ordinal) ? position + 1 : position;

    private static int SkipNamedClass(string pattern, int position)
    {
        int end = string.CompareOrdinal(pattern, position, "[:", 0, 2) == 0 ? pattern.IndexOf(":]", position + 2, StringComparison.Ordinal) : -1;
        return end >= 0 ? end + 2 : position + 1;
    }
}

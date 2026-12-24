using System.Text.RegularExpressions;

namespace Snip.Ripgrep.Matcher;

/// <summary>Splits an expression into its pieces, and tells which of them match a character or an anchor.</summary>
internal sealed class PatternAtomReader
{
    private static readonly Regex Token = new(
        """
        \G(?:
            (?<open>\((?:\?(?:(?<flags>[imsx-]+)(?<bare>\))|(?<flags>[imsx-]*):|<?[=!]|<[^>]*>))?)
          | (?<close>\))
          | (?<operator>[*+?|]|\{[0-9]+(?:,[0-9]*)?\})
          | (?<anchor>[$^]|\\[Az])
          | (?<atom>\[\^?\]?(?:\\.|-\[(?:\\.|[^\]\\])*\]|[^\]\\])*\]|\\[pP]\{[^}]*\}|\\u[0-9A-Fa-f]{4}|\\.|.)
        )
        """,
        RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture | RegexOptions.Singleline | RegexOptions.IgnorePatternWhitespace);

    private readonly Stack<Flags> outer = new();
    private Flags flags;

    private PatternAtomReader(bool isDotAll) => flags = new Flags(isDotAll, IsExtended: false, IsMultiline: true);

    /// <summary>Reads an expression.</summary>
    /// <param name="expression">A valid .NET expression, as <see cref="RustRegex.RustRegexTranslator"/> writes them.</param>
    /// <param name="isDotAll">Whether <c>.</c> matches a line feed at its start.</param>
    /// <returns>Its atoms and anchors, each once.</returns>
    public static IReadOnlyCollection<PatternAtom> Read(string expression, bool isDotAll) =>
        ReadTokens(expression, isDotAll).Select(token => token.Atom).OfType<PatternAtom>().ToHashSet();

    /// <summary>Splits an expression into its pieces, which together are all of it.</summary>
    /// <param name="expression">A valid .NET expression.</param>
    /// <param name="isDotAll">Whether <c>.</c> matches a line feed at its start.</param>
    public static IEnumerable<PatternToken> ReadTokens(string expression, bool isDotAll)
    {
        PatternAtomReader reader = new(isDotAll);
        int index = 0;
        while (index < expression.Length)
        {
            Match token = Token.Match(expression, index);
            int start = index;
            index = reader.flags.IsExtended && token.Value == "#" ? EndOfLine(expression, index) : index + token.Length;
            yield return new PatternToken(expression[start..index], reader.Take(token));
        }
    }

    // No line feed is -1, which as an unsigned number is past every end.
    private static int EndOfLine(string expression, int index) =>
        (int)Math.Min((uint)expression.IndexOf('\n', index), (uint)expression.Length);

    private PatternAtom? Take(Match token)
    {
        if (token.Groups["open"].Success)
        {
            Open(token.Groups["flags"].Value, token.Groups["bare"].Success);
        }
        else if (token.Groups["close"].Success)
        {
            // With -P, a parenthesis in a comment may close nothing.
            flags = outer.TryPop(out Flags before) ? before : flags;
        }

        return token.Groups["anchor"].Success || IsMatched(token) ? ToAtom(token) : null;
    }

    private PatternAtom ToAtom(Match token)
    {
        bool isAnchor = token.Groups["anchor"].Success;
        bool isWholeTextAnchor = isAnchor && (!flags.IsMultiline || token.Length > 1);
        return new PatternAtom(token.Value, isAnchor, isWholeTextAnchor, flags.IsDotAll);
    }

    /// <summary>Whether an atom is part of the pattern: under <c>(?x)</c>, white space and what starts a comment are not.</summary>
    private bool IsMatched(Match token) =>
        token.Groups["atom"].Success && !(flags.IsExtended && (token.Value == "#" || string.IsNullOrWhiteSpace(token.Value)));

    private void Open(string written, bool isBare)
    {
        if (!isBare)
        {
            outer.Push(flags);
        }

        string[] sides = written.Split('-', 2);
        flags = new Flags(Apply(sides, 's', flags.IsDotAll), Apply(sides, 'x', flags.IsExtended), Apply(sides, 'm', flags.IsMultiline));
    }

    /// <summary>What a flag is after <c>(?on-off)</c>.</summary>
    private static bool Apply(string[] sides, char flag, bool current)
    {
        bool isCleared = sides.Length > 1 && sides[1].Contains(flag);
        return !isCleared && (current || sides[0].Contains(flag));
    }

    private readonly record struct Flags(bool IsDotAll, bool IsExtended, bool IsMultiline);
}

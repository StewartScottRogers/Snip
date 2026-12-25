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
          | (?<atom>\[\^?\]?(?:\\.|-\[(?:\\.|[^\]\\])*\]|[^\]\\])*\]|\\[pP]\{[^}]*\}|\\u[0-9A-Fa-f]{4}|\\U[0-9A-F]{8}|\\.|.)
        )
        """,
        RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture | RegexOptions.Singleline | RegexOptions.IgnorePatternWhitespace);

    private readonly Stack<RegexOptions> outer = new();
    private RegexOptions flags;

    private bool IsExtended => flags.HasFlag(RegexOptions.IgnorePatternWhitespace);

    private PatternAtomReader(RegexOptions options) => flags = options;

    /// <summary>Reads an expression.</summary>
    /// <param name="expression">A valid .NET expression, as <see cref="RustRegex.RustRegexTranslator"/> writes them.</param>
    /// <param name="isDotAll">Whether <c>.</c> matches a line feed at its start.</param>
    /// <returns>Its atoms and anchors, each once.</returns>
    public static IReadOnlyCollection<PatternAtom> Read(string expression, bool isDotAll) =>
        ReadTokens(expression, isDotAll).Select(token => token.Atom).OfType<PatternAtom>().ToHashSet();

    /// <summary>Splits an expression into its pieces, which together are all of it.</summary>
    /// <param name="expression">A valid .NET expression.</param>
    /// <param name="isDotAll">Whether <c>.</c> matches a line feed at its start.</param>
    public static IEnumerable<PatternToken> ReadTokens(string expression, bool isDotAll) =>
        ReadTokens(expression, RegexOptions.Multiline | (isDotAll ? RegexOptions.Singleline : RegexOptions.None));

    /// <summary>Splits an expression into its pieces, which together are all of it.</summary>
    /// <param name="expression">A valid .NET expression.</param>
    /// <param name="options">Its options.</param>
    public static IEnumerable<PatternToken> ReadTokens(string expression, RegexOptions options)
    {
        PatternAtomReader reader = new(options);
        int index = 0;
        while (index < expression.Length)
        {
            Match token = Token.Match(expression, index);
            int start = index;
            index = reader.IsExtended && token.Value == "#" ? EndOfLine(expression, index) : index + token.Length;
            PatternAtom? atom = reader.Take(token);
            yield return new PatternToken(expression[start..index], atom, reader.flags);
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
            flags = outer.Pop();
        }

        return token.Groups["anchor"].Success || IsMatched(token) ? ToAtom(token) : null;
    }

    private PatternAtom ToAtom(Match token)
    {
        bool isAnchor = token.Groups["anchor"].Success;
        bool isWholeTextAnchor = isAnchor && (!flags.HasFlag(RegexOptions.Multiline) || token.Length > 1);
        return new PatternAtom(token.Value, isAnchor, isWholeTextAnchor, flags.HasFlag(RegexOptions.Singleline));
    }

    /// <summary>Whether an atom is part of the pattern: under <c>(?x)</c>, white space and what starts a comment are not.</summary>
    private bool IsMatched(Match token) =>
        token.Groups["atom"].Success && !(IsExtended && (token.Value == "#" || string.IsNullOrWhiteSpace(token.Value)));

    private void Open(string written, bool isBare)
    {
        if (!isBare)
        {
            outer.Push(flags);
        }

        string[] sides = written.Split('-', 2);
        flags = (flags | OptionsOf(sides[0])) & ~OptionsOf(string.Concat(sides[1..]));
    }

    private static RegexOptions OptionsOf(string written) => written.Aggregate(RegexOptions.None, (options, flag) => options | flag switch
    {
        'i' => RegexOptions.IgnoreCase,
        'm' => RegexOptions.Multiline,
        's' => RegexOptions.Singleline,
        _ => RegexOptions.IgnorePatternWhitespace,
    });
}

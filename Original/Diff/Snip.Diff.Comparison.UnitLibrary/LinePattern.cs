using System.Text;
using System.Text.RegularExpressions;

namespace Snip.Diff.Comparison;

/// <summary>
/// A regular expression of <c>-I</c>, <c>-F</c> or <c>-p</c>, matched anywhere in a line without its newline. It is matched in
/// time linear in the line unless it holds a back reference, <c>\&lt;</c> or <c>\&gt;</c>; and no one match takes longer than a
/// few seconds. That limit is for each match, not for the run: many lines that each come close to it make a run that long.
/// </summary>
public sealed class LinePattern
{
    private static readonly TimeSpan LongestMatch = TimeSpan.FromSeconds(5);

    private readonly Regex expression;
    private readonly Encoding encoding;

    private LinePattern(Regex expression, Encoding encoding)
    {
        this.expression = expression;
        this.encoding = encoding;
    }

    /// <summary>Reads an expression in the syntax GNU diff reads.</summary>
    /// <param name="pattern">The expression.</param>
    /// <param name="utf8">Whether the locale is a UTF-8 one; otherwise a character of a line is a byte.</param>
    /// <returns>The pattern.</returns>
    /// <exception cref="FormatException">diff refuses it; the message is diff's.</exception>
    public static LinePattern Compile(string pattern, bool utf8)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        Encoding encoding = utf8 ? Encoding.UTF8 : Encoding.Latin1;
        string characters = utf8 ? pattern : Encoding.Latin1.GetString(Encoding.UTF8.GetBytes(pattern));
        (string translated, bool backtracks) = GnuPatternTranslator.Translate(characters, utf8);
        RegexOptions options = RegexOptions.Singleline | RegexOptions.CultureInvariant;
        try
        {
            Regex expression = new(translated, backtracks ? options : options | RegexOptions.NonBacktracking, LongestMatch);
            return new LinePattern(expression, encoding);
        }
        catch (NotSupportedException)
        {
            // Repeats inside repeats that are too many for the engine.
            throw new FormatException("Regular expression too big");
        }
    }

    /// <summary>Tells whether a line holds a match.</summary>
    /// <param name="line">The line, its newline included when it has one.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    /// <exception cref="RegexMatchTimeoutException">The match takes too long.</exception>
    public bool Matches(ReadOnlySpan<byte> line)
    {
        ReadOnlySpan<byte> content = line.EndsWith((byte)'\n') ? line[..^1] : line;
        return expression.IsMatch(encoding.GetString(content));
    }
}

using System.Text.RegularExpressions;

namespace Snip.Fzf.Process.Templates;

/// <summary>How a field expression such as <c>{2}</c> splits an item into fields (fzf's <c>--delimiter</c>, its <c>Delimiter</c>).</summary>
public sealed class FzfPlaceholderDelimiter
{
    private FzfPlaceholderDelimiter(string? literal, Regex? pattern)
    {
        this.Literal = literal;
        this.Pattern = pattern;
    }

    /// <summary>Gets the AWK-style delimiter fzf uses without <c>--delimiter</c>: a field is a run of non-blanks and the blanks after it.</summary>
    public static FzfPlaceholderDelimiter Awk { get; } = new(null, null);

    /// <summary>Gets the literal text that ends each field, or <see langword="null"/>.</summary>
    public string? Literal { get; }

    /// <summary>Gets the regular expression whose matches end each field, or <see langword="null"/>.</summary>
    public Regex? Pattern { get; }

    /// <summary>A delimiter that is literal text.</summary>
    /// <param name="literal">The text that ends each field.</param>
    /// <returns>The delimiter.</returns>
    public static FzfPlaceholderDelimiter OfLiteral(string literal)
    {
        ArgumentNullException.ThrowIfNull(literal);
        return new FzfPlaceholderDelimiter(literal, null);
    }

    /// <summary>A delimiter that is a regular expression.</summary>
    /// <param name="pattern">The expression whose matches end each field.</param>
    /// <returns>The delimiter.</returns>
    public static FzfPlaceholderDelimiter OfPattern(Regex pattern)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        return new FzfPlaceholderDelimiter(null, pattern);
    }
}

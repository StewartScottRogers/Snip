using System.Text.RegularExpressions;
using Snip.GoRegex;

namespace Snip.Fzf.Query;

/// <summary>How fzf splits a candidate into fields (<c>-d</c>/<c>--delimiter</c>), as fzf 0.76.0's <c>Delimiter</c>.</summary>
public sealed class FzfFieldDelimiter
{
    private const string RegexMetaCharacters = "\\.+*?()|[]{}^$";

    private FzfFieldDelimiter(string? literal, Regex? pattern)
    {
        this.Literal = literal;
        this.Pattern = pattern;
    }

    /// <summary>Gets the AWK-style delimiter fzf uses without <c>-d</c>: fields are runs of non-blanks, each with the blanks after it.</summary>
    public static FzfFieldDelimiter Awk { get; } = new(null, null);

    /// <summary>Gets the literal string that ends each field, or <see langword="null"/>.</summary>
    public string? Literal { get; }

    /// <summary>Gets the regular expression whose matches end each field, or <see langword="null"/>.</summary>
    public Regex? Pattern { get; }

    /// <summary>Gets a value indicating whether fields are split AWK-style.</summary>
    public bool IsAwk => this.Literal is null && this.Pattern is null;

    /// <summary>Reads a <c>--delimiter</c> value as fzf's <c>delimiterRegexp</c> does: <c>\t</c> is a tab; one character, text with no regular expression metacharacter, or an expression Go refuses is literal; anything else is a regular expression in the syntax of Go, which is matched as Go matches it.</summary>
    /// <param name="value">The option's value, or <see langword="null"/> when the option is not given.</param>
    /// <returns>The delimiter.</returns>
    public static FzfFieldDelimiter FromOption(string? value)
    {
        if (value is null)
        {
            return Awk;
        }

        string text = value.Replace("\\t", "\t", StringComparison.Ordinal);
        if (text.EnumerateRunes().Count() == 1 || text.IndexOfAny(RegexMetaCharacters.ToCharArray()) < 0)
        {
            return new FzfFieldDelimiter(text, null);
        }

        try
        {
            return new FzfFieldDelimiter(null, new CompiledGoRegex(text, GoRegexVersion.Go127));
        }
        catch (ArgumentException)
        {
            return new FzfFieldDelimiter(text, null);
        }
    }
}

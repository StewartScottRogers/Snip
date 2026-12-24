using System.Text.RegularExpressions;

namespace Snip.Bat.Syntax.Definitions;

/// <summary>A pattern from a syntax definition, written for Oniguruma (Ruby syntax) and compiled to a .NET
/// <see cref="System.Text.RegularExpressions.Regex"/> the first time it is used.</summary>
public sealed class SyntaxRegex
{
    private const string NeverMatches = "(?!)";

    // Oniguruma gives up a search after 10 million retries and syntect takes that as no match. .NET counts time instead.
    private static readonly TimeSpan LongestSearch = TimeSpan.FromSeconds(5);

    private readonly TimeSpan longestSearch;
    private readonly Lazy<Regex> regex;

    /// <summary>Creates the pattern; nothing is translated or compiled until <see cref="Regex"/> is read.</summary>
    /// <param name="source">The Oniguruma pattern, variables already substituted.</param>
    public SyntaxRegex(string source)
        : this(source, LongestSearch)
    {
    }

    /// <summary>Creates the pattern with its own limit on how long one search may take.</summary>
    /// <param name="source">The Oniguruma pattern, variables already substituted.</param>
    /// <param name="longestSearch">The time after which a search gives up.</param>
    internal SyntaxRegex(string source, TimeSpan longestSearch)
    {
        ArgumentNullException.ThrowIfNull(source);
        Source = source;
        this.longestSearch = longestSearch;
        regex = new Lazy<Regex>(Compile);
    }

    /// <summary>The Oniguruma pattern, variables already substituted.</summary>
    public string Source { get; }

    /// <summary>The .NET pattern <see cref="Source"/> translates to, compiled on first use with
    /// <see cref="RegexOptions.Multiline"/>, since Oniguruma's <c>^</c> and <c>$</c> always match at line breaks. A pattern
    /// .NET cannot express (a back-reference to a group it does not have) never matches, so the text it would mark keeps the
    /// scopes around it.</summary>
    public Regex Regex => regex.Value;

    /// <summary>Finds the first match at or after an index.</summary>
    /// <param name="text">The text searched; anchors and lookbehinds see all of it.</param>
    /// <param name="start">The index the search starts at.</param>
    /// <returns>The match, or a failed one when there is none or the search backtracks past its time limit.</returns>
    public Match Search(string text, int start) => Search(text, start, out _);

    /// <summary>Finds the first match at or after an index, and tells a search that ended without an answer from one that found nothing.</summary>
    /// <param name="text">The text searched; anchors and lookbehinds see all of it.</param>
    /// <param name="start">The index the search starts at.</param>
    /// <param name="gaveUp">Whether the search backtracked past its time limit.</param>
    /// <returns>The match, or a failed one when there is none or the search gave up.</returns>
    internal Match Search(string text, int start, out bool gaveUp)
    {
        gaveUp = false;
        try
        {
            return Regex.Match(text, start);
        }
        catch (RegexMatchTimeoutException)
        {
            gaveUp = true;
            return Match.Empty;
        }
    }

    private Regex Compile()
    {
        try
        {
            return new Regex(OnigurumaPatternTranslator.Translate(Source), RegexOptions.Multiline | RegexOptions.CultureInvariant, longestSearch);
        }
        catch (ArgumentException)
        {
            return new Regex(NeverMatches);
        }
    }

    /// <inheritdoc/>
    public override string ToString() => Source;
}

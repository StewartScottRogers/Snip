namespace Snip.Ripgrep.Matcher;

/// <summary>The search options ripgrep builds its matcher from.</summary>
public sealed record MatcherOptions
{
    /// <summary>The patterns from <c>-e</c>, <c>-f</c> and the positional pattern, in order. None matches nothing.</summary>
    public IReadOnlyList<string> Patterns { get; init; } = [];

    /// <summary><c>-F</c>, <c>--fixed-strings</c>: every pattern is a literal.</summary>
    public bool FixedStrings { get; init; }

    /// <summary><c>-w</c>, <c>--word-regexp</c>: a match has no word character either side.</summary>
    public bool WordRegexp { get; init; }

    /// <summary><c>-x</c>, <c>--line-regexp</c>: a match is a whole line.</summary>
    public bool LineRegexp { get; init; }

    /// <summary><c>-s</c>, <c>-i</c> or <c>-S</c>.</summary>
    public CaseMode Case { get; init; }

    /// <summary><c>-v</c>, <c>--invert-match</c>: a line is selected when nothing matches it.</summary>
    public bool InvertMatch { get; init; }

    /// <summary><c>-U</c>, <c>--multiline</c>: a match may cross lines, so a pattern may name a line feed.</summary>
    public bool Multiline { get; init; }

    /// <summary><c>--multiline-dotall</c>: with <c>-U</c>, <c>.</c> matches a line feed too.</summary>
    public bool MultilineDotAll { get; init; }

    /// <summary><c>--no-unicode</c>: <c>\w</c>, <c>\d</c>, <c>\s</c> and <c>\b</c> are ASCII only.</summary>
    public bool NoUnicode { get; init; }

    /// <summary><c>--crlf</c> or <c>--null-data</c>.</summary>
    public LineTerminator LineTerminator { get; init; }

    /// <summary>
    /// Whether a pattern that names a NUL byte is refused, as ripgrep does with its default engine unless files are searched as text
    /// (<c>-a</c>, <c>--null-data</c>).
    /// </summary>
    public bool RefusesNul { get; init; }

    /// <summary><c>--regex-size-limit</c>: the most bytes ripgrep's default engine may take for the compiled patterns.</summary>
    public ulong RegexSizeLimit { get; init; } = 100 * 1024 * 1024;

    /// <summary>Stops the building of a matcher for a long list of plain texts, and each search with it (ADR-0456). Nothing else heeds it.</summary>
    public CancellationToken Cancellation { get; init; }

    /// <summary><c>-P</c>, <c>--pcre2</c>: patterns are in PCRE2 syntax (ADR-0034).</summary>
    public bool Pcre2 { get; init; }

    /// <summary>The longest one search may take when only .NET's backtracking engine can run the patterns, or when they are simulated (ADR-0301, ADR-0385).</summary>
    public TimeSpan BacktrackingLimit { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>The longest one search may take with that engine when the one that takes linear time can take over (ADR-0301).</summary>
    public TimeSpan LinearFallbackLimit { get; init; } = TimeSpan.FromSeconds(5);
}

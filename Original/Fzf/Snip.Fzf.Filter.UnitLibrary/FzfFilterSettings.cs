using Snip.Fzf.Options;
using Snip.Fzf.Query;

namespace Snip.Fzf.Filter;

/// <summary>
/// The settings of fzf's headless filter (<c>--filter</c>) that are not part of the query: how candidates are read,
/// ranked and printed. The fzf command maps its parsed options onto this record.
/// </summary>
public sealed record FzfFilterSettings
{
    /// <summary>Gets a value indicating whether matches are ranked (<c>--sort</c>, the default); <see langword="false"/> for <c>--no-sort</c>.</summary>
    public bool Sort { get; init; } = true;

    /// <summary>Gets the tiebreak criteria after the score, in order (<c>--tiebreak</c>); <see cref="FzfTiebreak.Index"/> ends the list.</summary>
    public IReadOnlyList<FzfTiebreak> Tiebreak { get; init; } = [FzfTiebreak.Length];

    /// <summary>Gets a value indicating whether the input order is reversed (<c>--tac</c>).</summary>
    public bool Tac { get; init; }

    /// <summary>Gets a value indicating whether the whole input is read before it is filtered (<c>--sync</c>). It changes the output only without <see cref="Sort"/> and <see cref="Tac"/>, where fzf otherwise ignores <see cref="Tail"/>.</summary>
    public bool Sync { get; init; }

    /// <summary>Gets a value indicating whether candidates end with NUL rather than a newline (<c>--read0</c>).</summary>
    public bool Read0 { get; init; }

    /// <summary>Gets a value indicating whether each printed line ends with NUL rather than a newline (<c>--print0</c>).</summary>
    public bool Print0 { get; init; }

    /// <summary>Gets a value indicating whether the query is printed before the matches (<c>--print-query</c>).</summary>
    public bool PrintQuery { get; init; }

    /// <summary>Gets the number of leading input lines that are a header, not candidates (<c>--header-lines</c>).</summary>
    public int HeaderLines { get; init; }

    /// <summary>Gets the number of last candidates kept (<c>--tail</c>), or <see langword="null"/> to keep every one. The filter ignores it without <see cref="Sort"/>, <see cref="Tac"/> and <see cref="Sync"/>, as fzf does.</summary>
    public int? Tail { get; init; }

    /// <summary>Gets the fields each candidate is matched on (<c>--with-nth</c>); empty to match the whole line, or when <see cref="WithNthTemplate"/> is given.</summary>
    public IReadOnlyList<FzfFieldRange> WithNth { get; init; } = [];

    /// <summary>Gets the template each candidate is matched on (<c>--with-nth</c>), used instead of <see cref="WithNth"/>; <see langword="null"/> when the option is absent or holds ranges.</summary>
    public FzfFieldTemplate? WithNthTemplate { get; init; }

    /// <summary>Gets the fields printed for each match (<c>--accept-nth</c>); empty to print the whole line, or when <see cref="AcceptNthTemplate"/> is given.</summary>
    public IReadOnlyList<FzfFieldRange> AcceptNth { get; init; } = [];

    /// <summary>Gets the template printed for each match (<c>--accept-nth</c>), used instead of <see cref="AcceptNth"/>; <see langword="null"/> when the option is absent or holds ranges.</summary>
    public FzfFieldTemplate? AcceptNthTemplate { get; init; }

    /// <summary>Gets the field delimiter of the <c>--with-nth</c> and <c>--accept-nth</c> fields (<c>--delimiter</c>).</summary>
    public FzfFieldDelimiter Delimiter { get; init; } = FzfFieldDelimiter.Awk;

    /// <summary>Gets a value indicating whether ANSI colour codes are removed before matching and printing (<c>--ansi</c>).</summary>
    public bool Ansi { get; init; }

    /// <summary>Gets the most threads that match at once (<c>--threads</c>); 0 or 1 for the caller's thread alone.</summary>
    public int Threads { get; init; }

    /// <summary>Gets how long the search is repeated and timed instead of printed (<c>--bench</c>); zero prints the matches. A negative one prints them too.</summary>
    public TimeSpan Bench { get; init; }

    /// <summary>The settings fzf's options give, <c>--with-nth</c> and <c>--accept-nth</c> each as ranges or a template.</summary>
    /// <param name="options">The parsed options.</param>
    /// <returns>The settings.</returns>
    public static FzfFilterSettings From(FzfOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return new FzfFilterSettings
        {
            Sort = options.Sort,
            Tiebreak = options.Tiebreak,
            Tac = options.Tac,
            Sync = options.Sync,
            Read0 = options.Read0,
            Print0 = options.Print0,
            PrintQuery = options.PrintQuery,
            HeaderLines = options.HeaderLines,
            Tail = options.Tail,
            WithNth = options.WithNth?.Ranges ?? [],
            WithNthTemplate = FzfFieldTemplate.FromSelection(options.WithNth),
            AcceptNth = options.AcceptNth?.Ranges ?? [],
            AcceptNthTemplate = FzfFieldTemplate.FromSelection(options.AcceptNth),
            Delimiter = FzfFieldDelimiter.FromOption(options.Delimiter),
            Ansi = options.Ansi,
            Threads = options.Threads,
            Bench = options.Bench,
        };
    }
}

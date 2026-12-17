namespace Snip.Ripgrep.Searcher.Search;

/// <summary>What one <see cref="SearchEvent"/> reports.</summary>
public enum SearchEventKind
{
    /// <summary>A line the matcher selects.</summary>
    Match,

    /// <summary>A line printed only as context: <c>-A</c>, <c>-B</c>, <c>-C</c> or <c>--passthru</c>.</summary>
    Context,

    /// <summary>A gap between two runs of printed lines, which ripgrep prints as its context separator (<c>--</c>).</summary>
    ContextBreak,

    /// <summary>The first NUL byte was read; <see cref="SearchEvent.ByteOffset"/> is its offset.</summary>
    BinaryData,
}

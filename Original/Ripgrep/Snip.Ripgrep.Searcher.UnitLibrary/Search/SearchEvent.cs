namespace Snip.Ripgrep.Searcher.Search;

/// <summary>One thing the searcher found, in the order ripgrep's searcher reports it to its printer.</summary>
/// <param name="Kind">What the event reports.</param>
/// <param name="LineNumber">The 1-based number of the line, or of the first of several; 0 for a context break or binary data.</param>
/// <param name="ByteOffset">The offset of the line's first byte, or of the NUL byte for binary data, in the bytes searched (after a BOM is stripped and the text transcoded to UTF-8).</param>
/// <param name="Line">The line's UTF-8 bytes with its terminator, if it had one; all the lines of matches that cross or share lines under <c>-U</c>; empty for a context break or binary data.</param>
public sealed record SearchEvent(SearchEventKind Kind, long LineNumber, long ByteOffset, ReadOnlyMemory<byte> Line)
{
    /// <summary>
    /// Everything searched, when the file is searched as one text (<c>-U</c>); empty line by line. The matches in <see cref="Line"/>, which
    /// may then hold several lines, can depend on what is around it.
    /// </summary>
    public ReadOnlyMemory<byte> WholeText { get; init; }

    /// <summary>
    /// Whether ripgrep's buffer holds text before the line, which its printer's matcher then sees: the line is not where the text searched
    /// starts for <c>\A</c>. False under <c>-U</c> where the file is searched as one text.
    /// </summary>
    public bool FollowsText { get; init; }

    /// <summary>
    /// Whether the line was reported as one without a match only because <c>-m</c>'s limit stopped the search for matches, so that it may
    /// hold some after all: under <c>-U -v -m</c>.
    /// </summary>
    public bool MayHoldMatches { get; init; }

    /// <summary>
    /// Whether ripgrep reports no break before the line although it does not follow the line reported before it: context after a match,
    /// where <c>--stop-on-nonmatch</c> under <c>-v</c> passed over the line between them.
    /// </summary>
    public bool FollowsGapWithoutBreak { get; init; }

    /// <summary>The event for a gap between two runs of printed lines.</summary>
    public static SearchEvent ContextBreak { get; } = new(SearchEventKind.ContextBreak, 0, 0, ReadOnlyMemory<byte>.Empty);

    /// <summary>The event for the first NUL byte, read at <paramref name="byteOffset"/>.</summary>
    /// <param name="byteOffset">The NUL byte's offset in the bytes searched.</param>
    /// <returns>A <see cref="SearchEventKind.BinaryData"/> event.</returns>
    public static SearchEvent BinaryData(long byteOffset) => new(SearchEventKind.BinaryData, 0, byteOffset, ReadOnlyMemory<byte>.Empty);
}

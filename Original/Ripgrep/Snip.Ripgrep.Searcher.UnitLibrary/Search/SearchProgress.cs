namespace Snip.Ripgrep.Searcher.Search;

/// <summary>How far one search has got, which <see cref="LineSearcher.Search(Stream, SearchProgress)"/> keeps up to date.</summary>
public sealed class SearchProgress
{
    /// <summary>Tells where the search has got to; replaced when a search starts.</summary>
    internal Func<long> Locate { get; set; } = () => 0;

    /// <summary>
    /// Counts the bytes ripgrep says it searched, in the bytes searched (after a byte-order mark is stripped and the text transcoded to
    /// UTF-8). ripgrep gives its searcher's position, which can be past the last line reported or before the last byte read (ADR-0340).
    /// Ask once, when the search has ended or was stopped and before the input is closed: under <c>-v</c> with <c>-m</c>, a memory-mapped
    /// file may be read on from where the search ended.
    /// </summary>
    /// <returns>The number of bytes.</returns>
    public long CountSearchedBytes() => Locate();
}

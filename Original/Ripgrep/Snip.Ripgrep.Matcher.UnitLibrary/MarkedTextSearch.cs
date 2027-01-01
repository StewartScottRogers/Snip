namespace Snip.Ripgrep.Matcher;

/// <summary>
/// Searches, in the place of the text given, the same text with its stray bytes marked (<see cref="StrayContinuationBytes"/>). The two are equally
/// long, so that a match has the same place in both.
/// </summary>
/// <param name="search">What searches the marked text.</param>
/// <param name="marked">The marked text.</param>
internal sealed class MarkedTextSearch(ITextSearch search, string marked) : ITextSearch
{
    /// <inheritdoc/>
    public bool IsMatch(string text) => search.IsMatch(marked);

    /// <inheritdoc/>
    public IEnumerable<CapturedMatch> FindEach(string text, int start) => search.FindEach(marked, start);

    /// <inheritdoc/>
    public CapturedMatch? FindInRest(string text, int start) => search.FindInRest(marked, start);
}

namespace Snip.Ripgrep.Matcher;

/// <summary>What a matcher searches texts of one kind with. Any number of threads may use it at once.</summary>
internal interface ITextSearch
{
    /// <summary>Whether anything in a text matches.</summary>
    /// <param name="text">The text.</param>
    /// <exception cref="PatternSearchException">The search took too long, or .NET failed.</exception>
    bool IsMatch(string text);

    /// <summary>
    /// Every match that starts at or after <paramref name="start"/>, leftmost first, found as it is asked for, without an empty match straight after another.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="start">Where the search starts.</param>
    /// <exception cref="PatternSearchException">A search took too long, or .NET failed.</exception>
    IEnumerable<CapturedMatch> FindEach(string text, int start);

    /// <summary>The leftmost match at or after <paramref name="start"/>, found as if the text began there; null when there is none.</summary>
    /// <param name="text">The text, which is kept as long as the caller keeps it.</param>
    /// <param name="start">Where the search starts.</param>
    /// <exception cref="PatternSearchException">The search took too long, or .NET failed.</exception>
    CapturedMatch? FindInRest(string text, int start);
}

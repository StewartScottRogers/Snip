namespace Snip.Ripgrep.Matcher;

/// <summary>A pattern made ready to be searched for. Any number of threads may use it at once.</summary>
internal interface ICompiledPattern
{
    /// <summary>Whether anything in a text matches.</summary>
    /// <param name="text">The text.</param>
    /// <exception cref="PatternSearchException">The search took too long, or too much.</exception>
    bool IsMatch(string text);

    /// <summary>The leftmost match at or after <paramref name="start"/>, or null; what is before it is seen by <c>^</c> and <c>\b</c>.</summary>
    /// <param name="text">The text.</param>
    /// <param name="start">Where the search starts.</param>
    /// <exception cref="PatternSearchException">The search took too long, or too much.</exception>
    CapturedMatch? FindInContext(string text, int start);

    /// <summary>The leftmost match at or after <paramref name="start"/>, as if the text began there; null when there is none.</summary>
    /// <param name="text">The text.</param>
    /// <param name="start">Where the search starts.</param>
    /// <exception cref="PatternSearchException">The search took too long, or too much.</exception>
    CapturedMatch? FindInRest(string text, int start);
}

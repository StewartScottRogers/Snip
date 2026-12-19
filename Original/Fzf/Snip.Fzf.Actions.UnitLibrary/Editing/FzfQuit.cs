using Snip.Fzf.Actions.Registry;

namespace Snip.Fzf.Actions.Editing;

/// <summary>What the <c>/eof</c> actions do on an empty query: fzf's <c>reqQuit</c>, a terminal request that ends the list.</summary>
internal static class FzfQuit
{
    /// <summary>Asks the finder to quit with exit code 130 and stops the action list.</summary>
    /// <param name="query">The query service.</param>
    /// <returns><see cref="FzfActionResult.Stop"/>.</returns>
    public static FzfActionResult Now(IFzfQueryService query)
    {
        query.RequestQuit();
        return FzfActionResult.Stop;
    }
}

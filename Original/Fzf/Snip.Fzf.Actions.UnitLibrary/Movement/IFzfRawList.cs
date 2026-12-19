using Snip.Fzf.Session.Matching;

namespace Snip.Fzf.Actions.Movement;

/// <summary>
/// The <c>--raw</c> view as <c>up-match</c>, <c>down-match</c> and <c>best</c> see it: in raw mode the list holds
/// every item and the matches are marked among them.
/// </summary>
public interface IFzfRawList
{
    /// <summary>Gets a value indicating whether the list is in raw mode (<c>--raw</c>, <c>toggle-raw</c>).</summary>
    bool IsRaw { get; }

    /// <summary>Gets the best-ranked match, or <see langword="null"/> when nothing matches the query.</summary>
    FzfMatchedItem? BestMatch { get; }

    /// <summary>Tells whether the query matches an item.</summary>
    /// <param name="itemIndex">The item's index among every record read.</param>
    /// <returns><see langword="true"/> when it matches.</returns>
    bool IsMatch(int itemIndex);
}

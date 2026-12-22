using Snip.Fzf.Actions.Movement;
using Snip.Fzf.Session.Matching;
using Snip.Fzf.Session.Selection;

namespace Snip.Fzf.Finder.Loop;

/// <summary>The list without <c>--raw</c>: it holds the matches and nothing else.</summary>
/// <param name="selection">The results shown.</param>
internal sealed class FzfMatchedOnlyList(FzfSelection selection) : IFzfRawList
{
    /// <inheritdoc/>
    public bool IsRaw => false;

    /// <inheritdoc/>
    public FzfMatchedItem? BestMatch => selection.Results.First;

    /// <inheritdoc/>
    public bool IsMatch(int itemIndex) => selection.Results.FindIndex(itemIndex) >= 0;
}

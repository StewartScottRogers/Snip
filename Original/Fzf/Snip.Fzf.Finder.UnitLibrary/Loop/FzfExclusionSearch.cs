using Snip.Fzf.Actions.Selection;

namespace Snip.Fzf.Finder.Loop;

/// <summary>Leaves items out of the candidates and searches again.</summary>
/// <param name="candidates">The candidates.</param>
/// <param name="search">The search.</param>
internal sealed class FzfExclusionSearch(FzfCandidates candidates, FzfFinderSearch search) : IFzfItemExclusion
{
    /// <inheritdoc/>
    public void Exclude(IReadOnlyList<int> itemIndexes)
    {
        candidates.Exclude(itemIndexes);
        search.SearchAgain();
    }
}

namespace Snip.Fzf.Actions.Selection;

/// <summary>Removes items from the candidates for the rest of the session (<c>exclude</c>, <c>exclude-multi</c>).</summary>
public interface IFzfItemExclusion
{
    /// <summary>Adds items to fzf's deny list and searches again without them.</summary>
    /// <param name="itemIndexes">The items' indexes among every record read.</param>
    void Exclude(IReadOnlyList<int> itemIndexes);
}

namespace Snip.Fzf.Actions.Movement;

/// <summary>
/// The list window as the movement actions see it: how many lines it shows (the page size) and which entry is at its
/// first row (the scroll offset), provided by the finder through <c>FzfActionContext</c>.
/// </summary>
public interface IFzfListViewport
{
    /// <summary>Gets how many list lines the window shows, without the prompt, info and header lines (fzf's <c>maxItems</c>); never negative.</summary>
    int MaxItems { get; }

    /// <summary>Gets or sets the position in the results of the entry shown first (fzf's <c>offset</c>).</summary>
    int Offset { get; set; }

    /// <summary>Gets the empty lines drawn between entries (<c>--gap</c>).</summary>
    int Gap { get; }

    /// <summary>Gets a value indicating whether an entry can take more than one line (<c>--multi-line</c> items, <c>--wrap</c> or <c>--gap</c>; fzf's <c>canSpanMultiLines</c>).</summary>
    bool CanSpanMultiLines { get; }

    /// <summary>Measures the entry at <paramref name="position"/> in the results (fzf's <c>numItemLines</c>).</summary>
    /// <param name="position">The entry's position in the results.</param>
    /// <param name="atMost">The most lines the entry may take.</param>
    /// <returns>Its lines and whether it overflowed <paramref name="atMost"/>.</returns>
    FzfItemLines MeasureItem(int position, int atMost);
}

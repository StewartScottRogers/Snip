using Snip.Fzf.Render.Layout;

namespace Snip.Fzf.Actions.Mouse;

/// <summary>The screen as last drawn, which <see cref="FzfMouseHandler"/> finds the clicked section and item on. The finder provides it.</summary>
public interface IFzfMouseScreen
{
    /// <summary>Gets where each section is.</summary>
    FzfScreenLayout Layout { get; }

    /// <summary>Gets the settings <see cref="Layout"/> was computed from, with the header and footer as actions have changed them.</summary>
    FzfLayoutSettings LayoutSettings { get; }

    /// <summary>Gets the columns of <c>--pointer</c> and <c>--marker</c> together, by which header and footer text is indented.</summary>
    int SignColumns { get; }

    /// <summary>Gets the columns <c>--prompt</c> takes (fzf's <c>promptLen</c>).</summary>
    int PromptColumns { get; }

    /// <summary>Gets how many runes of a long query are scrolled off to the left (fzf's <c>xoffset</c>).</summary>
    int QueryScroll { get; }

    /// <summary>Gets the average lines an entry on screen takes, at least 1 (fzf's <c>avgNumLines</c>, which also sizes the list's scroll bar).</summary>
    int AverageItemLines { get; }

    /// <summary>Tells which entry is drawn on a list line.</summary>
    /// <param name="line">The line, from 0 at the end of the list where its first entries are, without the input and header lines.</param>
    /// <returns>
    /// The entry's position in the results, or <see langword="null"/> on an empty line. An empty <c>--gap</c> line
    /// gives 0, since fzf 0.76.0 puts the cursor on the first entry when one is clicked (measured).
    /// </returns>
    int? ItemPositionAt(int line);
}

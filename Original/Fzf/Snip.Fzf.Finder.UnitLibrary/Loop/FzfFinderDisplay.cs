using Snip.Fzf.Actions.Movement;
using Snip.Fzf.Actions.Selection;
using Snip.Fzf.Options.Typed.Sizes;
using Snip.Fzf.Render.Layout;
using Snip.Fzf.Render.List;
using Snip.Fzf.Render.ListAdvanced;
using Snip.Fzf.Render.Sections;
using Snip.Fzf.Session.Selection;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Finder.Loop;

/// <summary>The finder's look, size and layout, and the list window as the movement actions see it.</summary>
/// <param name="selection">The results the list shows.</param>
/// <param name="look">The look to start with.</param>
internal sealed class FzfFinderDisplay(FzfSelection selection, FzfFinderLook look) : IFzfListViewport, IFzfListLayout, IFzfInputSwitch, IFzfPreviewWindowSwitch
{
    private FzfScreenLayout? layout;

    /// <summary>Gets or sets the look; setting it lays the screen out again.</summary>
    public FzfFinderLook Look
    {
        get;
        set
        {
            field = value;
            Changed();
        }
    } = look;

    /// <summary>Gets or sets the columns and rows the finder has; setting it lays the screen out again.</summary>
    public TerminalSize Size
    {
        get;
        set
        {
            field = value;
            Changed();
        }
    }

    /// <summary>Gets or sets what gives the finder's rows on a terminal of some rows.</summary>
    public Func<int, int> RowsOf { get; set; } = rows => FzfFinderHeight.Rows(rows, look.Layout);

    /// <summary>Gets where each section is.</summary>
    public FzfScreenLayout Layout => layout ??= FzfScreenLayout.Compute(Size, Look.Layout);

    /// <summary>Gets or sets a value indicating whether something shown changed since the screen was last drawn.</summary>
    public bool IsDrawPending { get; set; }

    /// <summary>Gets or sets how many runes of a long query are scrolled off to the left on the screen last drawn.</summary>
    public int QueryScroll { get; set; }

    /// <summary>Gets or sets a value indicating whether a <c>--height</c> finder has the whole terminal (<c>toggle-zoom</c>); <see cref="Fit"/> applies it.</summary>
    public bool IsZoomed { get; set; }

    /// <summary>Gets or sets what the counter shows in place of its own text, asked before each frame is composed (<c>--info-command</c>).</summary>
    public Func<FzfInfoView, CancellationToken, ValueTask<FzfInfoView>> DescribeInfo { get; set; } = (info, _) => ValueTask.FromResult(info);

    /// <summary>Gets where the results go.</summary>
    public FzfListArea ListArea => FzfFinderComposer.ListAreaOf(Layout, Look.Layout.Layout);

    /// <inheritdoc/>
    public int MaxItems => ListArea.Rows;

    /// <inheritdoc/>
    public int Offset { get; set; }

    /// <inheritdoc/>
    public int Gap => Look.List.Gap;

    /// <inheritdoc/>
    public bool CanSpanMultiLines => Look.List.SpansLines;

    /// <inheritdoc/>
    FzfLayout IFzfListLayout.Layout => Look.Layout.Layout;

    /// <inheritdoc/>
    public bool IsInputHidden
    {
        get => Look.Layout.Inputless;
        set => Look = Look with { Layout = Look.Layout with { Inputless = value } };
    }

    /// <inheritdoc/>
    public bool IsPreviewShown => Layout.Preview is not null;

    /// <summary>Gets the lines a result takes on average, for the scroll bar.</summary>
    public int AverageLines => FzfItemLineCounter.Average(TextAt, selection.Results.Count, Offset, MaxItems, WrapColumns, Look.List);

    private int WrapColumns => FzfItemLineCounter.WrapColumns(ListArea.Columns, Layout.ScrollbarColumns, Look.List);

    /// <summary>Takes the size a terminal leaves the finder.</summary>
    /// <param name="terminal">The terminal's size.</param>
    public void Fit(TerminalSize terminal) => Size = IsZoomed ? terminal : terminal with { Rows = RowsOf(terminal.Rows) };

    /// <inheritdoc/>
    public void HidePreview() => Look = Look with { Layout = Look.Layout with { HasPreviewCommand = false } };

    /// <inheritdoc/>
    public FzfItemLines MeasureItem(int position, int atMost)
    {
        (int lines, bool overflows) = FzfItemLineCounter.Of(TextAt(position), atMost, WrapColumns, Look.List);
        return new FzfItemLines(lines, overflows);
    }

    private string TextAt(int position) => selection.Results.Items[position].Item.MatchText;

    private void Changed()
    {
        layout = null;
        IsDrawPending = true;
    }
}

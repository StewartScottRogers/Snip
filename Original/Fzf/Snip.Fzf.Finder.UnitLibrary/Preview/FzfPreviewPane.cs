using Snip.Fzf.Actions.Preview;
using Snip.Fzf.Finder.Loop;
using Snip.Fzf.Options.Typed.PreviewWindow;
using Snip.Fzf.Render.Layout;
using Snip.Fzf.Render.Preview;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Finder.Preview;

/// <summary>
/// What the preview window shows: the output, where it is scrolled to, and the drawing of both, translated from fzf 0.76.0's
/// <c>reqPreviewDisplay</c>, <c>printPreview</c> and <c>printPreviewDelayed</c> (<c>src/terminal.go</c>, MIT).
/// </summary>
/// <param name="session">The finder's state.</param>
internal sealed class FzfPreviewPane(FzfFinderSession session) : IFzfPreviewScreen
{
    private static readonly FzfPreviewView Blank = new([], 0);

    private readonly FzfFinderDisplay display = session.Display;
    private FzfScreenLayout? laidOut;
    private FzfPreviewWindowSpec measured = session.Display.Look.Layout.Preview;
    private FzfPreviewView view = Blank;
    private PrintedText printed = PrintedText.None;
    private ArraySegment<string> lines = ArraySegment<string>.Empty;
    private string spinner = string.Empty;
    private long version;
    private long prints;
    private bool isPending;

    /// <summary>Gets or sets the window whose layout and scroll position this draws.</summary>
    public FzfPreviewWindow Window { get; set; } = null!;

    /// <summary>Gets or sets how the preview is drawn: its label, wrap sign, scroll bar and tab stop.</summary>
    public FzfPreviewSettings Settings
    {
        get;
        set
        {
            field = value;
            display.IsDrawPending = true;
        }
    } = FzfPreviewSettings.From(session.Options, session.Request.ReadEnvironmentVariable);

    /// <summary>Gets a value indicating whether the terminal's size or a section changed since the preview was last laid out.</summary>
    public bool IsLayoutStale => !ReferenceEquals(display.Layout, laidOut);

    // Hiding the window forgets the lines by setting their count to 0.
    private ArraySegment<string> ShownLines => lines[..Math.Min(lines.Count, Window.Text.LineCount)];

    /// <summary>Shows what a command has printed.</summary>
    /// <param name="output">The output.</param>
    public void Show(FzfPreviewOutput output)
    {
        if (version != output.Version || isPending)
        {
            StartVersion(output.Version);
        }

        lines = output.Lines;
        spinner = output.Spinner;
        Window.Text.LineCount = lines.Count;
        ScrollTo(output.Offset);
        Print();
    }

    /// <summary>Shows <c>Loading ..</c> over the lines still there, unless this command has already printed some.</summary>
    /// <param name="commandVersion">The command's version.</param>
    public void ShowLoading(long commandVersion)
    {
        if (version != commandVersion)
        {
            version = commandVersion;
            isPending = true;
        }

        if (Window.IsPreviewShown && (Window.Text.LineCount == 0 || printed.Version != version))
        {
            view = new FzfPreviewView(ShownLines, Window.Text.Offset) { IsLoading = true, Print = prints };
            display.IsDrawPending = true;
        }
    }

    /// <inheritdoc/>
    public FzfPreviewPlacement LayOut(FzfPreviewWindowSpec layout, bool mayShow)
    {
        bool wasShown = laidOut?.Preview is not null;
        display.Look = display.Look with { Layout = display.Look.Layout with { Preview = layout, HasPreviewCommand = mayShow } };
        laidOut = display.Layout;
        printed = PrintedText.None;
        if (!wasShown)
        {
            // A window that comes onto the screen is empty until a command prints.
            view = Blank;
        }

        return new FzfPreviewPlacement(!ReferenceEquals(laidOut.ActivePreview, layout), laidOut.Preview?.Content.Height);
    }

    /// <inheritdoc/>
    public FzfInfoSeparator SeparatorFor(FzfPreviewWindowSpec layout, bool hasCommand)
    {
        measured = layout;
        FzfLayoutSettings settings = display.Look.Layout with { Preview = layout, HasPreviewCommand = hasCommand };
        FzfScreenLayout placed = FzfScreenLayout.Compute(display.Size, settings);
        return new FzfInfoSeparator(placed.InputLines > 1, placed.HasSeparator ? 1 : 0);
    }

    /// <inheritdoc/>
    public void RedrawPreview()
    {
        printed = PrintedText.None;
        Print();
    }

    /// <inheritdoc/>
    public void RedrawInfo()
    {
        // Only an alternative not in use changed, so the window stays; the separator depends on every alternative.
        display.Look = display.Look with { Layout = display.Look.Layout with { Preview = measured } };
        laidOut = display.Layout;
    }

    /// <summary>Paints the preview where the layout has it.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="layout">Where each section is.</param>
    public void Paint(ScreenFrame frame, FzfScreenLayout layout)
    {
        if (layout.Preview is not FzfSection section)
        {
            return;
        }

        FzfPreviewSettings onThisTerminal = Settings with { TerminalSize = session.Request.Terminal.Size };
        bool isScrollable = new FzfPreviewPainter(onThisTerminal, display.Look.Styles).Paint(frame, section, Window.ActiveLayout, view);
        if (view != Blank)
        {
            Window.Text.IsScrollable = isScrollable;
        }
    }

    private void ScrollTo(int? offset)
    {
        FzfPreviewText text = Window.Text;
        FzfPreviewScrolling scrolling = new(Window.ActiveLayout, Window.Height ?? 0);
        if (text.Following == FzfPreviewFollowing.On && display.Layout.Preview is FzfSection section)
        {
            text.Offset = scrolling.Following(lines, text.Offset, Settings, section.Content.Width);
        }
        else if (offset is int first)
        {
            text.Offset = scrolling.Constrained(first, lines.Count);
        }
    }

    private void StartVersion(long newVersion)
    {
        FzfPreviewText text = Window.Text;
        bool follows = Window.ActiveLayout.Follow;
        version = newVersion;
        isPending = false;
        text.ResetFollowing(follows);
        text.Offset = follows ? 0 : text.Offset;
    }

    private void Print()
    {
        if (!Window.IsPreviewShown)
        {
            return;
        }

        PrintedText now = new(version, ShownLines.Count, Window.Text.Offset);
        bool isUnchanged = now == printed;
        prints += isUnchanged ? 0 : 1;
        view = new FzfPreviewView(ShownLines, Window.Text.Offset) { Spinner = spinner, IsUnchanged = isUnchanged, Print = prints };
        printed = now;
        display.IsDrawPending = true;
    }

    /// <summary>What was last printed: printed again unchanged, the painter leaves the scroll bar of long text as it is.</summary>
    private readonly record struct PrintedText(long Version, int LineCount, int Offset)
    {
        public static PrintedText None { get; } = new(long.MinValue, 0, 0);
    }
}

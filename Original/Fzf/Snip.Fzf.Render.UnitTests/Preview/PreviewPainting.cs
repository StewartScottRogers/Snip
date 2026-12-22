using Snip.Fzf.Options;
using Snip.Fzf.Options.Typed.Border;
using Snip.Fzf.Render.Borders;
using Snip.Fzf.Render.Layout;
using Snip.Fzf.Render.Theme;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.Preview;

/// <summary>Paints a preview the way the finder will: laid out, scrolled and drawn from fzf's options.</summary>
internal sealed class PreviewPainting
{
    /// <summary>The preview of fzf's <paramref name="arguments"/> on a screen of 40 columns.</summary>
    public PreviewPainting(int rows, params string[] arguments)
        : this(new TerminalSize(40, rows), arguments)
    {
    }

    /// <summary>The preview of fzf's <paramref name="arguments"/> on a screen.</summary>
    public PreviewPainting(TerminalSize screen, params string[] arguments)
    {
        FzfOptions options = FzfStylesMeasured.OptionsOf(["--preview=x", .. arguments]);
        Layout = FzfScreenLayout.Compute(screen, FzfLayoutSettings.From(options, FzfBorderStyles.UnixDefault));
        Settings = FzfPreviewSettings.From(options, _ => null);
        Styles = FzfStyles.From(options, _ => null, TerminalColourDepth.Extended256);
        Frame = new ScreenFrame(screen);
        Scrolling = new FzfPreviewScrolling(Layout.ActivePreview, Settings, Section.Content.Width, Section.Content.Height);
    }

    public ScreenFrame Frame { get; }

    public FzfScreenLayout Layout { get; }

    public FzfSection Section => Layout.Preview!;

    public FzfPreviewSettings Settings { get; }

    public FzfPreviewScrolling Scrolling { get; }

    public FzfStyles Styles { get; }

    /// <summary>Paints lines from the offset the options ask for, <c>{2}</c> being fzf's quoted <c>'3'</c>.</summary>
    public bool Paint(params string[] lines) => Paint(new FzfPreviewView(lines, OffsetOf(lines)));

    public bool Paint(FzfPreviewView view) => new FzfPreviewPainter(Settings, Styles).Paint(Frame, Section, Layout.ActivePreview, view);

    public int OffsetOf(string[] lines) => Layout.ActivePreview.Follow
        ? Scrolling.Following(lines, 0)
        : Scrolling.Constrained(Scrolling.Initial(expression => expression.Replace("{2}", "'3'", StringComparison.Ordinal)), lines.Length);

    /// <summary>The text of the preview's rows, its border included.</summary>
    public string[] Rows()
    {
        FzfRectangle window = Section.Window;
        return [.. Enumerable.Range(window.Top, window.Height).Select(row =>
            string.Concat(Enumerable.Range(window.Left, window.Width).Select(column => Frame[row, column].Grapheme)))];
    }

    /// <summary>The style of a cell of the preview's text.</summary>
    public CellStyle StyleAt(int row, int column) => Frame[Section.Content.Top + row, Section.Content.Left + column].Style;
}

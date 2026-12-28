using Snip.Fzf.Options.Typed.PreviewWindow;
using Snip.Fzf.Render.Borders;
using Snip.Fzf.Render.Layout;
using Snip.Fzf.Render.Theme;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.Preview;

/// <summary>
/// Draws the preview into a frame as fzf 0.76.0 does (<c>renderPreviewArea</c>, <c>renderPreviewScrollbar</c>,
/// <c>renderPreviewSpinner</c> and <c>printPreviewDelayed</c> in <c>src/terminal.go</c>, MIT): the border and its label, the
/// <c>~N</c> header lines and the lines from the offset on, the scrollbar, and the scroll position or <c>Loading ..</c> at
/// the top right. Kitty, Sixel and iTerm2 graphics go into the frame as pass-throughs; links in the output are not drawn.
/// </summary>
/// <param name="settings">The preview's settings.</param>
/// <param name="styles">The theme's styles.</param>
public sealed class FzfPreviewPainter(FzfPreviewSettings settings, FzfStyles styles)
{
    private const string LoadingMessage = "Loading ..";
    private const int LoadingMessageDots = 2;

    // fzf fills the preview with preview-bg and draws its text in preview-fg without that element's attributes. A reversed
    // default-coloured preview-fg drops the background from its own pair, so the border's pair gives it.
    private readonly CellStyle blank = new(TerminalColour.Default, styles.PreviewBorder.Background, CellAttributes.None);
    private readonly CellStyle plain = new(styles.PreviewText.Foreground, styles.PreviewBorder.Background, CellAttributes.None);

    /// <summary>Draws the preview.</summary>
    /// <param name="frame">The frame to draw in.</param>
    /// <param name="section">The preview's rectangles and border (<see cref="FzfScreenLayout.Preview"/>).</param>
    /// <param name="spec">The preview window's layout in effect (<see cref="FzfScreenLayout.ActivePreview"/>).</param>
    /// <param name="view">What it shows.</param>
    /// <returns>Whether fzf takes the preview for scrollable: the preview's scroll actions work, and its position is shown.</returns>
    public bool Paint(ScreenFrame frame, FzfSection section, FzfPreviewWindowSpec spec, FzfPreviewView view)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(section);
        ArgumentNullException.ThrowIfNull(spec);
        ArgumentNullException.ThrowIfNull(view);
        Clear(frame, section.Content);
        FzfBorderLabel label = new(settings.Label, settings.LabelPosition, styles.PreviewLabel, settings.Ellipsis) { Tabstop = settings.Tabstop, Colored = settings.Colored };
        FzfBorderPainter.Paint(frame, section.Window, new FzfBorder(section.Border, settings.Unicode, styles.PreviewBorder, label));
        if (section.Content.Height == 0 || section.Content.Width == 0)
        {
            return false;
        }

        bool isScrollable = PaintText(frame, section.Content, spec, view);
        if (settings.Scrollbar.Length > 0)
        {
            PaintScrollbar(frame, section, spec, view);
        }

        if (view.IsLoading)
        {
            PaintAtTopRight(frame, section.Content, LoadingMessageIn(section.Content.Width));
        }
        else
        {
            PaintProgress(frame, section.Content, view, isScrollable, spec.Info);
        }

        return isScrollable;
    }

    /// <summary><c>getScrollbar</c>: the rows the bar takes and the row it starts in, both zero when all the lines fit.</summary>
    internal static (int Length, int Start) ScrollbarOf(int lines, int rows, int offset)
    {
        if (lines <= rows)
        {
            return (0, 0);
        }

        long length = Math.Max(1, (long)rows * rows / lines);
        long start = Math.Min(rows - length, (rows - length) * offset / (lines - rows));
        return ((int)length, (int)start);
    }

    /// <summary><c>trimMessage</c>: the loading message cut to <paramref name="width"/> columns, ending in two dots or as many as fit.</summary>
    private static string LoadingMessageIn(int width) => width >= LoadingMessage.Length
        ? LoadingMessage
        : LoadingMessage[..Math.Max(0, width - LoadingMessageDots)] + new string('.', Math.Min(width, LoadingMessageDots));

    private void Clear(ScreenFrame frame, FzfRectangle content)
    {
        string row = new(' ', content.Width);
        for (int index = 0; index < content.Height; index++)
        {
            FrameText.Print(frame, content.Top + index, content.Left, row, blank);
        }
    }

    /// <summary>Draws the header lines and the lines from the offset on, and tells whether the preview is scrollable.</summary>
    private bool PaintText(ScreenFrame frame, FzfRectangle content, FzfPreviewWindowSpec spec, FzfPreviewView view)
    {
        FzfPreviewTextWindow window = new(frame, content, settings);
        FzfPreviewTextPainter painter = new(window, settings, spec.Wrap, spec.WrapWord, plain, view.Print);
        int headerLines = FzfPreviewScrolling.HeaderLinesOf(spec);
        (bool isHeaderFull, IReadOnlyList<string> body) = PaintHeader(painter, window, view, headerLines, content.Height);
        (bool isFull, int firstEndedLine) = painter.Paint(body, Math.Max(0, view.Offset - headerLines));
        bool isRedrawn = view.IsUnchanged || view.IsLoading;
        return isHeaderFull || isFull || (isRedrawn && StopsEarly(firstEndedLine, body.Count)) || IsLongOrScrolled(view, headerLines, content.Height);
    }

    /// <summary>
    /// Draws the <c>~N</c> header lines when they stay fixed, and gives whether they filled the preview and which lines are
    /// drawn from the offset on.
    /// </summary>
    private (bool IsFull, IReadOnlyList<string> Body) PaintHeader(FzfPreviewTextPainter painter, FzfPreviewTextWindow window, FzfPreviewView view, int headerLines, int height)
    {
        // A separate pass over the header would go on inside an image, which takes more rows than its line.
        if (!HasHeader(headerLines, view, height) || view.Lines.Take(headerLines).Any(FzfPreviewPassThroughs.ContainsImage))
        {
            return (false, view.Lines);
        }

        bool isFull = painter.Paint([.. view.Lines.Take(headerLines)], 0).IsFull;
        window.RestartRow(blank);
        return (isFull, [.. view.Lines.Skip(headerLines)]);
    }

    /// <summary>Whether fzf's redraw of unchanged output, which stops after the first line that left room in its row, leaves lines out.</summary>
    private static bool StopsEarly(int firstEndedLine, int lines) => firstEndedLine >= 0 && firstEndedLine < lines - 1;

    private static bool IsLongOrScrolled(FzfPreviewView view, int headerLines, int height) =>
        !view.IsLoading && (view.Offset > headerLines || view.Lines.Count > height);

    /// <summary>Whether the header lines stay fixed: fzf ignores <c>~N</c> when the output or the preview is no longer than that.</summary>
    private static bool HasHeader(int headerLines, FzfPreviewView view, int height) => headerLines > 0 && headerLines < Math.Min(view.Lines.Count, height);

    private static bool IsWithin(int row, int start, int length) => row >= start && row < start + length;

    private void PaintScrollbar(ScreenFrame frame, FzfSection section, FzfPreviewWindowSpec spec, FzfPreviewView view)
    {
        int headerLines = FzfPreviewScrolling.HeaderLinesOf(spec);
        int rows = Math.Max(0, section.Content.Height - headerLines);
        int lines = view.Lines.Count - (HasHeader(headerLines, view, section.Content.Height) ? headerLines : 0);
        (int length, int start) = ScrollbarOf(lines, rows, Math.Min(lines - rows, view.Offset - headerLines));
        int column = section.Window.Left + section.Window.Width - (section.Border.HasRight() ? FzfBorderEdges.SideColumns : 1);
        for (int row = 0; row < rows; row++)
        {
            string shown = IsWithin(row, start, length) ? settings.Scrollbar : " ";
            FrameText.Print(frame, section.Content.Top + headerLines + row, column, shown, styles.PreviewScrollbar);
        }
    }

    /// <summary><c>renderPreviewSpinner</c>: the spinner, and the scroll position when it is shown and there is anywhere to scroll.</summary>
    private void PaintProgress(ScreenFrame frame, FzfRectangle content, FzfPreviewView view, bool isScrollable, bool showsPosition)
    {
        if (!isScrollable || !showsPosition)
        {
            FrameText.Print(frame, content.Top, content.Left + content.Width - 1, view.Spinner, styles.PreviewSpinner);
            return;
        }

        string spinner = view.Spinner.Length > 0 ? view.Spinner + " " : string.Empty;
        int width = content.Width - spinner.Length;
        if (width > 0)
        {
            string position = FormattableString.Invariant($"{view.Offset + 1L}/{view.Lines.Count}");
            string shown = position[..Math.Min(position.Length, width)];
            PaintAtTopRight(frame, content, shown);
            FrameText.Print(frame, content.Top, content.Left + width - shown.Length, spinner, styles.PreviewSpinner);
        }
    }

    private void PaintAtTopRight(ScreenFrame frame, FzfRectangle content, string text)
    {
        CellStyle style = styles.Info with { Attributes = styles.Info.Attributes | CellAttributes.Reverse };
        FrameText.Print(frame, content.Top, content.Left + content.Width - text.Length, text, style);
    }
}

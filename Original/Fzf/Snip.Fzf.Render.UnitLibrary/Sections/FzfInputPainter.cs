using System.Text;
using Snip.Fzf.Options;
using Snip.Fzf.Render.Layout;
using Snip.Fzf.Render.List;
using Snip.Fzf.Render.Theme;
using Snip.Fzf.Terminal.Model;
using Snip.Fzf.Terminal.Output;

namespace Snip.Fzf.Render.Sections;

/// <summary>
/// Draws fzf 0.76.0's input line (<c>printPrompt</c>, <c>updatePromptOffset</c> and <c>placeCursor</c> in
/// <c>src/terminal.go</c>, MIT): the prompt, then the query scrolled so the cursor shows, or the ghost text while the query
/// is empty. Under <c>--no-input</c> it draws nothing.
/// </summary>
/// <param name="settings">The prompt and ghost text.</param>
/// <param name="listSettings">The list options, whose layout, tab stop, ellipsis and scrolling the input shares.</param>
/// <param name="styles">The theme's styles.</param>
public sealed class FzfInputPainter(FzfInputSettings settings, FzfListSettings listSettings, FzfStyles styles)
{
    /// <summary>Draws the input line where <paramref name="layout"/> puts it: in its own section, or on the list's line nearest the edge.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="layout">The screen's layout.</param>
    /// <param name="view">What the input shows.</param>
    /// <returns>The cursor's place, the scroll offset to keep, and where an inline counter starts.</returns>
    public FzfPaintedInput Paint(ScreenFrame frame, FzfScreenLayout layout, FzfInputView view)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(view);
        FzfSectionWindow window = FzfSectionWindow.Of(frame, layout, layout.Input, styles.Query, listSettings.Layout, styles);
        if (layout.InputLines == 0 || window.IsEmpty)
        {
            return new FzfPaintedInput(null, view.HorizontalOffset, 0);
        }

        int width = window.Area.Width;
        FzfPromptText prompt = FzfPromptText.Parse(settings.Prompt, listSettings.Tabstop);
        FzfRowWriter writer = window.Clear(0);
        prompt.Write(writer, width - 1 - layout.ScrollbarColumns, styles.Prompt, listSettings);
        VisibleQuery query = VisibleQueryOf(view, Math.Max(1, width - prompt.Width - 1));
        int endColumn = prompt.Width + WriteQueryOrGhost(writer, query, view, Math.Max(1, width - prompt.Width - 1));
        int cursorColumn = Math.Min(prompt.Width + query.BeforeWidth, width - 1);
        return new FzfPaintedInput(CursorOnScreen(frame.Size, window.RowOf(0), window.Area.Left + cursorColumn), query.Offset, endColumn);
    }

    /// <summary>The cursor, kept at the last row and column as a terminal keeps it when a window runs past a small screen.</summary>
    private static FrameCursor CursorOnScreen(TerminalSize size, int row, int column) =>
        new(Math.Min(row, size.Rows - 1), Math.Min(column, size.Columns - 1));

    /// <summary>Draws the query, or the ghost text in place of an empty one, and gives the columns before an inline counter.</summary>
    private int WriteQueryOrGhost(FzfRowWriter writer, VisibleQuery query, FzfInputView view, int maxWidth)
    {
        if (query.Text.Length == 0 && settings.Ghost.Length > 0)
        {
            writer.Write(FzfSectionText.Fitting(settings.Ghost, listSettings.Tabstop, maxWidth), styles.Ghost);
            return FzfDisplayWidth.Of(settings.Ghost);
        }

        writer.Write(query.Text, QueryStyle(view));
        return query.Width + 1;
    }

    private CellStyle QueryStyle(FzfInputView view)
    {
        if (view.IsSearchDisabled)
        {
            return styles.DisabledQuery;
        }

        return view.IsBlocked ? styles.Query with { Attributes = styles.Query.Attributes | CellAttributes.Dim } : styles.Query;
    }

    /// <summary>
    /// <c>updatePromptOffset</c>: scrolls no further than the cursor needs, keeps the last offset within half the width
    /// of that, and fills what is left after the cursor.
    /// </summary>
    private VisibleQuery VisibleQueryOf(FzfInputView view, int maxWidth)
    {
        int tabstop = listSettings.Tabstop;
        Rune[] query = [.. view.Query.EnumerateRunes()];
        int least = FzfLeftTrim.Trim(query[..view.Cursor], maxWidth, 0, tabstop).Trimmed;
        int offset = Math.Clamp(view.HorizontalOffset, least, least + (Math.Min(maxWidth, view.Cursor) / 2));
        Rune[] before = FzfLeftTrim.Trim(query[offset..view.Cursor], maxWidth, 0, tabstop).Runes;
        int beforeWidth = FzfRowText.WidthWithLimit(before, tabstop, int.MaxValue);
        string after = FzfSectionText.Fitting(string.Concat(query[view.Cursor..]), tabstop, maxWidth - beforeWidth);
        int afterWidth = FzfRowText.WidthWithLimit([.. after.EnumerateRunes()], tabstop, int.MaxValue);
        return new VisibleQuery(string.Concat(before) + after, beforeWidth, beforeWidth + afterWidth, offset);
    }

    /// <summary>The part of the query that shows.</summary>
    /// <param name="Text">Its text.</param>
    /// <param name="BeforeWidth">The columns before the cursor.</param>
    /// <param name="Width">All its columns.</param>
    /// <param name="Offset">The runes scrolled off its left.</param>
    private readonly record struct VisibleQuery(string Text, int BeforeWidth, int Width, int Offset);
}

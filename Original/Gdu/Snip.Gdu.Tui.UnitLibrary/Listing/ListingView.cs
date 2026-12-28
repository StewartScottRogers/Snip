using System.Globalization;
using Snip.Gdu.Analysis;
using Snip.Gdu.Report.Text;
using Snip.Gdu.Tui.Devices;
using Snip.Gdu.Tui.Screen;
using Snip.Gdu.Tui.Widgets;

namespace Snip.Gdu.Tui.Listing;

/// <summary>Draws the listing: the header, the path, the rows and the footer after the filters' input lines, which are a page of their own.</summary>
/// <param name="options">The UI's options.</param>
/// <param name="theme">The colours.</param>
/// <param name="browser">What is listed.</param>
/// <param name="disks">The disks shown while nothing is listed, or <see langword="null"/>.</param>
internal sealed class ListingView(GduTuiOptions options, TuiTheme theme, DirectoryBrowser browser, DiskScreen? disks)
{
    /// <summary>The header while there is no message.</summary>
    public const string HeaderText = " gdu ~ Use arrow keys to navigate, press ? for help ";

    // The path and the footer.
    private const int RowsAroundTable = 2;

    private readonly ListingRowFormatter formatter = new(options, theme);
    private readonly DiskTableView? diskTable = disks is null ? null : new DiskTableView(options, theme, disks.Disks);

    /// <summary>The rows of the screen that hold the table: below the header and the path, above the footer.</summary>
    /// <param name="screenRows">The screen's height.</param>
    /// <returns>The first of them and how many there are.</returns>
    public (int FirstRow, int Height) TableRows(int screenRows)
    {
        int pathRow = options.HeaderIsHidden ? 0 : 1;
        return (pathRow + 1, Math.Max(0, screenRows - pathRow - RowsAroundTable));
    }

    /// <summary>Draws the whole screen.</summary>
    /// <param name="screen">The frame.</param>
    /// <param name="header">The header's text.</param>
    /// <param name="pathNote">What follows the path, with its tags, or <see langword="null"/>.</param>
    public void Draw(ScreenBuffer screen, string header, string? pathNote = null)
    {
        (int firstRow, int tableHeight) = TableRows(screen.Rows);
        int pathRow = firstRow - 1;
        if (!options.HeaderIsHidden)
        {
            DrawBar(screen, 0, 0, theme.Header, new StyledText().Append(header, theme.Header));
        }

        if (browser.Current is not null)
        {
            DrawPath(screen, pathRow, browser.CurrentPath, pathNote);
            DrawRows(screen, pathRow + 1, tableHeight);
        }
        else if (diskTable is not null)
        {
            DrawPath(screen, pathRow, disks!.LastPath);
            diskTable.Draw(screen, pathRow + 1, tableHeight);
        }

        int inputs = FooterLayout.InputWidths(screen.Columns, browser.Filters.Open.Count).Sum();
        DrawBar(screen, pathRow + tableHeight + 1, inputs, theme.Footer, Footer());
    }

    // Before the first scan of a disk gdu has no path to show.
    private void DrawPath(ScreenBuffer screen, int row, string path, string? note = null)
    {
        if (path.Length > 0 || browser.Current is not null)
        {
            // The path is never read for tags; the note is.
            TaggedText line = new TaggedText(theme.Strong).Append($" --- {path} ---");
            DrawLine(screen, row, 0, line.AppendTagged(note ?? string.Empty).Text);
        }
    }

    private static void DrawLine(ScreenBuffer screen, int row, int column, StyledText text) =>
        screen.Put(row, column, text.Wrap(screen.Columns - column)[0], screen.Columns - column);

    private static void DrawBar(ScreenBuffer screen, int row, int column, CellStyle style, StyledText text)
    {
        screen.Fill(new ScreenArea(row, column, 1, screen.Columns - column), ScreenCell.Space(new CellStyle(default, style.Background)));
        DrawLine(screen, row, column, text);
    }

    private void DrawRows(ScreenBuffer screen, int firstRow, int height)
    {
        browser.ScrollToSelection(height);
        List<StyledText> texts = [.. browser.Rows.Skip(browser.FirstVisibleRow).Take(height).Select(row => formatter.Format(row, browser))];
        int width = Math.Min(screen.Columns, texts.Select(text => text.Width).DefaultIfEmpty().Max());
        for (int index = 0; index < texts.Count; index++)
        {
            int row = firstRow + index;
            screen.Put(row, 0, texts[index], width);
            // tview compares columns with bytes, so only a name far too long for the row is marked as cut off.
            if (texts[index].Width > texts[index].PrintedBytes(width))
            {
                screen.Put(row, width - 1, new StyledText().Append("…", screen[row, width - 1].Style), 1);
            }

            ColourWholeRow(screen, new ScreenArea(row, 0, 1, width + 1), browser.FirstVisibleRow + index);
        }
    }

    // Both colours go on to one column past the longest row, whatever the length of this one.
    private void ColourWholeRow(ScreenBuffer screen, ScreenArea area, int index)
    {
        if (index == browser.SelectedRow)
        {
            screen.Restyle(area, theme.SelectedRow);
        }
        else if (ListingRowFormatter.IsShownAsMarked(browser.Rows[index], browser))
        {
            screen.ChangeBackground(area, theme.MarkedRow.Background);
        }
    }

    private StyledText Footer() => browser.Current is null
        ? diskTable?.Footer() ?? new TaggedText(theme.Footer).Append(" No items to display. ").Text
        : ListingFooter();

    private StyledText ListingFooter()
    {
        TaggedText text = new(theme.Footer);
        if (browser.MarkedItems.Count > 0)
        {
            // Before the first tag, so in the bar's own colours, also without colours.
            text.Append(" Selected items: ").AppendTagged(theme.FooterNumberTag).Append(browser.MarkedItems.Count.ToString(CultureInfo.InvariantCulture));
        }

        text.AppendTagged(theme.FooterTextTag).Append(" Total disk usage: ");
        text.AppendFooterNumber(theme, DiskSizeText.Format(browser.Totals.DiskUsage, options.SizeText)).Append(" Apparent size: ");
        text.AppendFooterNumber(theme, DiskSizeText.Format(browser.Totals.ApparentSize, options.SizeText)).Append(" Items: ");
        text.AppendFooterNumber(theme, browser.Totals.ItemCount.ToString(CultureInfo.InvariantCulture));

        // gdu writes the config file's sort name as it is, so its tags count.
        text.Append(" Sorting by: ").AppendTagged(browser.SortName).Append(browser.SortOrder == DiskSortOrder.Ascending ? " asc" : " desc");
        if (browser.Filters[ListingFilterKind.Type] is { Length: > 0 } types)
        {
            text.Append(" Type filter: ").AppendTagged(theme.FooterNumberTag).Append(types).AppendTagged(theme.FooterTextTag);
        }

        return text.Append(options.TimeFilterText).Text;
    }
}

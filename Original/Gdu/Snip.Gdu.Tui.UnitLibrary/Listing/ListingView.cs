using System.Globalization;
using Snip.Gdu.Analysis;
using Snip.Gdu.Report.Text;
using Snip.Gdu.Tui.Screen;
using Snip.Gdu.Tui.Widgets;

namespace Snip.Gdu.Tui.Listing;

/// <summary>Draws the listing: the header, the path, the rows and the footer after the filters' input lines, which are a page of their own.</summary>
/// <param name="options">The UI's options.</param>
/// <param name="theme">The colours.</param>
/// <param name="browser">What is listed.</param>
internal sealed class ListingView(GduTuiOptions options, TuiTheme theme, DirectoryBrowser browser)
{
    /// <summary>The header while there is no message.</summary>
    public const string HeaderText = " gdu ~ Use arrow keys to navigate, press ? for help ";

    private const int RowsAroundTable = 3;

    private readonly ListingRowFormatter formatter = new(options, theme);

    /// <summary>Draws the whole screen.</summary>
    /// <param name="screen">The frame.</param>
    /// <param name="header">The header's text.</param>
    public void Draw(ScreenBuffer screen, string header)
    {
        int tableHeight = Math.Max(0, screen.Rows - RowsAroundTable);
        DrawBar(screen, 0, 0, new StyledText().Append(header, theme.Bar));
        if (browser.Current is not null)
        {
            DrawLine(screen, 1, 0, new StyledText().Append($" --- {browser.CurrentPath} ---", theme.Strong));
            DrawRows(screen, tableHeight);
        }

        int inputs = FooterLayout.InputWidths(screen.Columns, browser.Filters.Open.Count).Sum();
        DrawBar(screen, tableHeight + 2, inputs, Footer());
    }

    private static void DrawLine(ScreenBuffer screen, int row, int column, StyledText text) =>
        screen.Put(row, column, text.Wrap(screen.Columns - column)[0], screen.Columns - column);

    private void DrawBar(ScreenBuffer screen, int row, int column, StyledText text)
    {
        screen.Fill(new ScreenArea(row, column, 1, screen.Columns - column), ScreenCell.Space(new CellStyle(default, theme.Bar.Background)));
        DrawLine(screen, row, column, text);
    }

    private void DrawRows(ScreenBuffer screen, int height)
    {
        browser.ScrollToSelection(height);
        List<StyledText> texts = [.. browser.Rows.Skip(browser.FirstVisibleRow).Take(height).Select(row => formatter.Format(row, browser))];
        int width = Math.Min(screen.Columns, texts.Select(text => text.Width).DefaultIfEmpty().Max());
        for (int index = 0; index < texts.Count; index++)
        {
            int row = index + 2;
            screen.Put(row, 0, texts[index], width);
            // tview compares columns with bytes, so only a name far too long for the row is marked as cut off.
            if (texts[index].Width > texts[index].PrintedBytes(width))
            {
                screen.Put(row, width - 1, new StyledText().Append("…", screen[row, width - 1].Style), 1);
            }

            if (browser.FirstVisibleRow + index == browser.SelectedRow)
            {
                screen.Restyle(new ScreenArea(row, 0, 1, width + 1), theme.SelectedRow);
            }
        }
    }

    private StyledText Footer()
    {
        StyledText text = new();
        if (browser.Current is null)
        {
            return text.Append(" No items to display. ", theme.Bar);
        }

        text.Append(" Total disk usage: ", theme.FooterText);
        AppendSize(text, browser.Totals.DiskUsage);
        text.Append(" Apparent size: ", theme.FooterText);
        AppendSize(text, browser.Totals.ApparentSize);
        text.Append(" Items: ", theme.FooterText);
        text.Append(browser.Totals.ItemCount.ToString(CultureInfo.InvariantCulture), theme.FooterNumber);
        text.Append($" Sorting by: {SortKeyName(browser.SortKey)} {(browser.SortOrder == DiskSortOrder.Ascending ? "asc" : "desc")}", theme.FooterText);
        if (browser.Filters[ListingFilterKind.Type] is { Length: > 0 } types)
        {
            text.Append(" Type filter: ", theme.FooterText).Append(types, theme.FooterNumber);
        }

        return text.Append(options.TimeFilterText, theme.FooterText);
    }

    private static string SortKeyName(DiskSortKey key) => key switch
    {
        DiskSortKey.Name => "name",
        DiskSortKey.ItemCount => "itemCount",
        DiskSortKey.ModificationTime => "mtime",
        _ => "size",
    };

    private void AppendSize(StyledText text, long size)
    {
        (string number, string unit) = SizeParts.Split(DiskSizeText.Format(size, options.SizeText));
        text.Append(number, theme.FooterNumber).Append(unit, theme.FooterText);
    }
}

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

    // The path and the footer.
    private const int RowsAroundTable = 2;

    private readonly ListingRowFormatter formatter = new(options, theme);

    /// <summary>Draws the whole screen.</summary>
    /// <param name="screen">The frame.</param>
    /// <param name="header">The header's text.</param>
    public void Draw(ScreenBuffer screen, string header)
    {
        int pathRow = options.HeaderIsHidden ? 0 : 1;
        int tableHeight = Math.Max(0, screen.Rows - pathRow - RowsAroundTable);
        if (!options.HeaderIsHidden)
        {
            DrawBar(screen, 0, 0, theme.Header, new StyledText().Append(header, theme.Header));
        }

        if (browser.Current is not null)
        {
            DrawLine(screen, pathRow, 0, new StyledText().Append($" --- {browser.CurrentPath} ---", theme.Strong));
            DrawRows(screen, pathRow + 1, tableHeight);
        }

        int inputs = FooterLayout.InputWidths(screen.Columns, browser.Filters.Open.Count).Sum();
        DrawBar(screen, pathRow + tableHeight + 1, inputs, theme.Footer, Footer());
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

            if (browser.FirstVisibleRow + index == browser.SelectedRow)
            {
                screen.Restyle(new ScreenArea(row, 0, 1, width + 1), theme.SelectedRow);
            }
        }
    }

    private StyledText Footer()
    {
        TaggedText text = new(theme.Footer);
        if (browser.Current is null)
        {
            return text.Append(" No items to display. ").Text;
        }

        text.AppendTagged(theme.FooterTextTag).Append(" Total disk usage: ");
        AppendNumber(text, DiskSizeText.Format(browser.Totals.DiskUsage, options.SizeText)).Append(" Apparent size: ");
        AppendNumber(text, DiskSizeText.Format(browser.Totals.ApparentSize, options.SizeText)).Append(" Items: ");
        AppendNumber(text, browser.Totals.ItemCount.ToString(CultureInfo.InvariantCulture));

        // gdu writes the config file's sort name as it is, so its tags count.
        text.Append(" Sorting by: ").AppendTagged(browser.SortName).Append(browser.SortOrder == DiskSortOrder.Ascending ? " asc" : " desc");
        if (browser.Filters[ListingFilterKind.Type] is { Length: > 0 } types)
        {
            text.Append(" Type filter: ").AppendTagged(theme.FooterNumberTag).Append(types).AppendTagged(theme.FooterTextTag);
        }

        return text.Append(options.TimeFilterText).Text;
    }

    private TaggedText AppendNumber(TaggedText text, string number)
    {
        (string digits, string unit) = SizeParts.Split(number);
        return text.AppendTagged(theme.FooterNumberTag).Append(digits).AppendTagged(theme.FooterTextTag).Append(unit);
    }
}

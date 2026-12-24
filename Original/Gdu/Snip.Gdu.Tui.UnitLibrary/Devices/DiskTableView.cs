using Snip.Gdu.Analysis;
using Snip.Gdu.Report.Devices;
using Snip.Gdu.Report.Text;
using Snip.Gdu.Tui.Listing;
using Snip.Gdu.Tui.Screen;
using Snip.Gdu.Tui.Widgets;

namespace Snip.Gdu.Tui.Devices;

/// <summary>Draws the table of disks and its footer, as gdu's <c>showDevices</c> and tview's table.</summary>
/// <param name="options">The UI's options.</param>
/// <param name="theme">The colours.</param>
/// <param name="browser">What is listed.</param>
internal sealed class DiskTableView(GduTuiOptions options, TuiTheme theme, DiskBrowser browser)
{
    private static readonly string[] Headings = ["Device name", "Size", "Used", "Used part", "Free", "Mount point"];

    /// <summary>Draws the rows that fit. A column is as wide as the widest text of these rows, and the last that fits is cut off.</summary>
    /// <param name="screen">The frame.</param>
    /// <param name="firstRow">The table's first row on the screen.</param>
    /// <param name="height">Its height.</param>
    public void Draw(ScreenBuffer screen, int firstRow, int height)
    {
        browser.ScrollToSelection(height);
        List<StyledText[]> rows = [.. browser.Disks.Select(CellsOf).Prepend(HeadingCells()).Skip(browser.FirstVisibleRow).Take(height)];
        int column = 0;
        for (int index = 0; index < Headings.Length && column < screen.Columns; index++)
        {
            StyledText[] texts = [.. rows.Select(row => row[index])];
            int width = Math.Min(screen.Columns - column, texts.Select(text => text.Width).DefaultIfEmpty().Max());
            foreach ((int row, StyledText text) in texts.Index())
            {
                DrawCell(screen, firstRow + row, column, text, width);
            }

            column += width + 1;
        }

        int selected = browser.SelectedRow - browser.FirstVisibleRow;
        if (selected < rows.Count)
        {
            screen.Restyle(new ScreenArea(firstRow + selected, 0, 1, Math.Min(column, screen.Columns)), theme.SelectedRow);
        }
    }

    /// <summary>Gives the footer: what the disks hold together and how they are sorted.</summary>
    public StyledText Footer()
    {
        TaggedText text = new(theme.Footer);
        text.Append(" Total usage: ").AppendFooterNumber(theme, DiskSizeText.Format(browser.Disks.Sum(disk => disk.Capacity.Used), options.SizeText));
        return text.Append(" Sorting by: ").AppendTagged(browser.Sorting.Name).Append(browser.Sorting.Order == DiskSortOrder.Ascending ? " asc" : " desc").Text;
    }

    // tview compares columns with bytes, tags included, so a text only a little too long is not marked as cut off.
    private static void DrawCell(ScreenBuffer screen, int row, int column, StyledText text, int width)
    {
        screen.Put(row, column, text, width);
        if (text.Width > text.PrintedBytes(width))
        {
            screen.Put(row, column + width - 1, new StyledText().Append("…", screen[row, column + width - 1].Style), 1);
        }
    }

    private StyledText[] HeadingCells() => [.. Headings.Select(heading => new StyledText().Append(heading, theme.TableText))];

    // As in gdu, what looks like a tag in a name of the system acts as one here; the path above the scan shows the name as it is.
    private StyledText[] CellsOf(MountedDisk disk) =>
    [
        Tagged(theme.DiskNameTag).AppendTagged(disk.Device).Text,
        SizeCell(string.Empty, disk.Capacity.Size),
        SizeCell(theme.DiskUsedTag, disk.Capacity.Used),
        Tagged(string.Empty).Append(UsedPart(disk.Capacity)).Text,
        SizeCell(string.Empty, disk.Capacity.Free),
        Tagged(theme.DiskNameTag).AppendTagged(disk.MountPoint).Text,
    ];

    private StyledText SizeCell(string tag, long size)
    {
        (string number, string unit) = SizeParts.Split(DiskSizeText.Format(size, options.SizeText));
        return Tagged(tag).Append(number).AppendTagged(TuiTheme.PlainTag).Append(unit).Text;
    }

    private TaggedText Tagged(string tag) => new TaggedText(theme.TableText).AppendTagged(tag);

    // A disk of no size has nothing used. A network file system may tell of more free space than it has.
    private string UsedPart(DiskCapacity capacity)
    {
        int percentage = capacity.Size > 0 ? Math.Max(0, (int)((double)capacity.Used / capacity.Size * 100)) : 0;
        return options.UseUnicodeBars ? UsageBar.Blocks(percentage) : UsageBar.Hashes(percentage).Trim();
    }
}

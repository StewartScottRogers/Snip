using System.Globalization;
using Snip.Gdu.Analysis;
using Snip.Gdu.Report.Text;
using Snip.Gdu.Scanner;
using Snip.Gdu.Tui.Screen;
using Snip.Gdu.Tui.Widgets;

namespace Snip.Gdu.Tui.Listing;

/// <summary>Writes the listing's rows as gdu's <c>formatFileRow</c> does.</summary>
/// <param name="options">The UI's options.</param>
/// <param name="theme">The colours.</param>
internal sealed class ListingRowFormatter(GduTuiOptions options, TuiTheme theme)
{
    private const int FlagWidth = 1;
    private const int SizeWidth = 10;
    private const int ItemCountWidth = 6;
    private const string Mark = "✓ ";
    private const string NoMark = "  ";

    // The lengths of the tags gdu writes: [-::] or [::b], [#rrggbb::b] and [aqua::b].
    private const int PlainTag = 5;
    private const int ColourTag = 12;
    private const int LinkTag = 9;

    private int BarWidth => Bar(0).Length;

    /// <summary>Writes one row.</summary>
    /// <param name="row">The row.</param>
    /// <param name="browser">The listing it is part of.</param>
    public StyledText Format(ListingRow row, DirectoryBrowser browser)
    {
        if (row.Item is null)
        {
            return new StyledText().Append(new string(' ', ColumnsWidth(browser)), default).Tag(PlainTag).Append("/..", theme.Strong);
        }

        StyledText text = new();
        bool isMarked = browser.MarkedItems.Contains(row.Item);
        bool isOneColour = row.IsIgnored || isMarked;
        CellStyle plain = PlainStyle(row.IsIgnored, isMarked);
        CellStyle strong = plain with { IsBold = true };
        CellStyle number = StyleOf(theme.RowNumber, isOneColour, strong);
        text.Append(row.Item.Flag.ToString(), plain);
        AppendSize(text, row, browser, number, strong);
        AppendOptionalColumns(text, row.Item, browser.Columns, number, strong);
        text.Append(MarkColumn(isMarked, browser), strong);
        AppendName(text, row.Item, DiskItemOrder.IsVirtualTop(browser.Current!), isOneColour, strong);
        return text;
    }

    private CellStyle PlainStyle(bool isIgnored, bool isMarked) =>
        isIgnored ? theme.IgnoredRow : isMarked ? theme.MarkedRow : default;

    // The column is there while anything is marked.
    private static string MarkColumn(bool isMarked, DirectoryBrowser browser) =>
        browser.MarkedItems.Count == 0 ? string.Empty : isMarked ? Mark : NoMark;

    // A marked or ignored row is in one colour.
    private static CellStyle StyleOf(CellStyle own, bool isOneColour, CellStyle strong) => isOneColour ? strong : own;

    private static int TagOf(CellStyle style) => style.Foreground.Kind == TerminalColourKind.Rgb ? ColourTag : PlainTag;

    private static int Percentage(ListingRow row, DirectoryBrowser browser)
    {
        (long part, long whole) = browser.Columns.ShowApparentSize
            ? (row.Item!.ApparentSize, browser.BarMaxima.ApparentSize)
            : (row.Item!.DiskUsage, browser.BarMaxima.DiskUsage);
        return row.IsIgnored || part <= 0 ? 0 : (int)((double)part / whole * 100.0);
    }

    private int ColumnsWidth(DirectoryBrowser browser) =>
        FlagWidth + SizeWidth + BarWidth
        + (browser.Columns.ShowItemCount ? ItemCountWidth + 1 : 0)
        + (browser.Columns.ShowModificationTime ? ModificationTimeText(default).Length : 0)
        + (browser.MarkedItems.Count > 0 ? NoMark.Length : 0);

    private void AppendSize(StyledText text, ListingRow row, DirectoryBrowser browser, CellStyle number, CellStyle strong)
    {
        (string value, string unit) = SizeParts.Split(DiskSizeText.Format(browser.Columns.ShowApparentSize ? row.Item!.ApparentSize : row.Item!.DiskUsage, options.SizeText));
        text.Tag(TagOf(number)).Append(value.PadLeft(SizeWidth - unit.Length), number).Tag(PlainTag).Append(unit + Bar(Percentage(row, browser)), strong);
    }

    private void AppendOptionalColumns(StyledText text, DiskItem item, ListingColumns columns, CellStyle number, CellStyle strong)
    {
        if (columns.ShowItemCount)
        {
            string count = ItemCountText.Format(DiskItemOrder.DisplayedItemCount(item));
            string digits = count.TrimEnd('k', 'M', 'G');
            string unit = count[digits.Length..];
            text.Tag(TagOf(number)).Append(digits.PadLeft(ItemCountWidth - unit.Length), number).Tag(PlainTag).Append(unit + " ", strong);
        }

        if (columns.ShowModificationTime)
        {
            text.Tag(TagOf(number)).Append(ModificationTimeText(item.ModificationTime), number).Tag(PlainTag);
        }
    }

    private void AppendName(StyledText text, DiskItem item, bool isScannedRoot, bool isOneColour, CellStyle strong)
    {
        if (options.ShowSymlinkTarget && item is DiskFile { SymlinkTarget.Length: > 0 } link)
        {
            AppendLinkName(text, link, StyleOf(theme.LinkName, isOneColour, strong), strong);
        }
        else
        {
            AppendPlainName(text, item, isScannedRoot, StyleOf(theme.DirectoryName, isOneColour, strong), strong);
        }
    }

    private static void AppendLinkName(StyledText text, DiskFile link, CellStyle nameStyle, CellStyle strong) =>
        text.Tag(nameStyle == strong ? 0 : LinkTag).Append(link.Name, nameStyle).Tag(PlainTag).Append(" -> " + link.SymlinkTarget, strong);

    private void AppendPlainName(StyledText text, DiskItem item, bool isScannedRoot, CellStyle directoryStyle, CellStyle strong)
    {
        if (isScannedRoot)
        {
            text.Tag(TagOf(directoryStyle)).Append(item.FullPath, directoryStyle);
        }
        else if (item is DiskDirectory)
        {
            text.Tag(TagOf(directoryStyle)).Append("/" + item.Name, directoryStyle);
        }
        else
        {
            text.Append(item.Name, strong);
        }
    }

    private string Bar(int percentage) => options.UseUnicodeBars ? UsageBar.Blocks(percentage) : UsageBar.Hashes(percentage);

    private string ModificationTimeText(DateTimeOffset time) =>
        TimeZoneInfo.ConvertTime(time, options.TimeZone).ToString("yyyy'-'MM'-'dd HH':'mm':'ss' '", CultureInfo.InvariantCulture);
}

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
            return new StyledText().Append(new string(' ', ColumnsWidth(browser.Columns)), default).Tag(PlainTag).Append("/..", theme.Strong);
        }

        StyledText text = new();
        CellStyle plain = row.IsIgnored ? theme.IgnoredRow : default;
        CellStyle strong = plain with { IsBold = true };
        CellStyle number = row.IsIgnored ? strong : theme.RowNumber;
        text.Append(row.Item.Flag.ToString(), plain);
        AppendSize(text, row, browser, number, strong);
        AppendOptionalColumns(text, row.Item, browser.Columns, number, strong);
        AppendName(text, row, DiskItemOrder.IsVirtualTop(browser.Current!), strong);
        return text;
    }

    private static int TagOf(CellStyle style) => style.Foreground.Kind == TerminalColourKind.Rgb ? ColourTag : PlainTag;

    private static int Percentage(ListingRow row, DirectoryBrowser browser)
    {
        (long part, long whole) = browser.Columns.ShowApparentSize
            ? (row.Item!.ApparentSize, browser.BarMaxima.ApparentSize)
            : (row.Item!.DiskUsage, browser.BarMaxima.DiskUsage);
        return row.IsIgnored || part <= 0 ? 0 : (int)((double)part / whole * 100.0);
    }

    private int ColumnsWidth(ListingColumns columns) =>
        FlagWidth + SizeWidth + BarWidth
        + (columns.ShowItemCount ? ItemCountWidth + 1 : 0)
        + (columns.ShowModificationTime ? ModificationTimeText(default).Length : 0);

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

    private void AppendName(StyledText text, ListingRow row, bool isScannedRoot, CellStyle strong)
    {
        if (options.ShowSymlinkTarget && row.Item is DiskFile { SymlinkTarget.Length: > 0 } link)
        {
            AppendLinkName(text, link, row.IsIgnored ? strong : theme.LinkName, strong);
        }
        else
        {
            AppendPlainName(text, row, isScannedRoot, strong);
        }
    }

    private static void AppendLinkName(StyledText text, DiskFile link, CellStyle nameStyle, CellStyle strong) =>
        text.Tag(nameStyle == strong ? 0 : LinkTag).Append(link.Name, nameStyle).Tag(PlainTag).Append(" -> " + link.SymlinkTarget, strong);

    private void AppendPlainName(StyledText text, ListingRow row, bool isScannedRoot, CellStyle strong)
    {
        DiskItem item = row.Item!;
        CellStyle directoryStyle = row.IsIgnored ? strong : theme.DirectoryName;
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

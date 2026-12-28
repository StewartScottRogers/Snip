using System.Globalization;
using Snip.Gdu.Analysis;
using Snip.Gdu.Report.Text;
using Snip.Gdu.Scanner;
using Snip.Gdu.Tui.Screen;
using Snip.Gdu.Tui.Widgets;

namespace Snip.Gdu.Tui.Listing;

/// <summary>Writes the listing's rows as gdu's <c>formatFileRow</c> does, with its tags in the same places.</summary>
/// <param name="options">The UI's options.</param>
/// <param name="theme">The colours.</param>
internal sealed class ListingRowFormatter(GduTuiOptions options, TuiTheme theme)
{
    private const int FlagWidth = 1;
    private const int SizeWidth = 10;
    private const int PercentageWidth = 7;
    private const int ItemCountWidth = 6;
    // An export can give an item a size far larger than the sum of all, or that sum can wrap around below 0; no terminal shows more of its bar than this.
    private const int LargestPercentage = 100_000;

    private const string Mark = "✓ ";
    private const string NoMark = "  ";

    private int BarWidth => Bar(0).Length;

    /// <summary>Writes one row.</summary>
    /// <param name="row">The row.</param>
    /// <param name="browser">The listing it is part of.</param>
    public StyledText Format(ListingRow row, DirectoryBrowser browser)
    {
        if (row.Item is null)
        {
            return new TaggedText(default).Append(new string(' ', ColumnsWidth(browser))).AppendTagged(TuiTheme.BoldTag).Append("/..").Text;
        }

        bool isMarked = browser.MarkedItems.Contains(row.Item);
        bool isOneColour = row.IsIgnored || isMarked;
        string numberTag = isOneColour ? TuiTheme.BoldTag : theme.RowNumberTag;
        TaggedText text = new(PlainStyle(row.IsIgnored, isMarked));
        text.Append(row.Item.Flag.ToString());
        AppendSize(text, row, browser, numberTag);
        AppendOptionalColumns(text, row, browser, numberTag);
        text.Append(MarkColumn(isMarked, browser));
        if (row.Collapsed is { } collapsed)
        {
            AppendCollapsedName(text, collapsed, DiskItemOrder.IsVirtualTop(browser.Current!), isOneColour);
        }
        else
        {
            AppendName(text, row.Item, DiskItemOrder.IsVirtualTop(browser.Current!), isOneColour);
        }

        return text.Text;
    }

    /// <summary>Tells whether a row has a marked item's colours, which an ignored one does not.</summary>
    /// <param name="row">The row.</param>
    /// <param name="browser">The listing it is part of.</param>
    public static bool IsShownAsMarked(ListingRow row, DirectoryBrowser browser) =>
        !row.IsIgnored && row.Item is not null && browser.MarkedItems.Contains(row.Item);

    private CellStyle PlainStyle(bool isIgnored, bool isMarked) =>
        isIgnored ? theme.IgnoredRow : isMarked ? theme.MarkedRow : default;

    // The column is there while anything is marked.
    private static string MarkColumn(bool isMarked, DirectoryBrowser browser) =>
        browser.MarkedItems.Count == 0 ? string.Empty : isMarked ? Mark : NoMark;

    private static double Percentage(long part, long whole, bool isIgnored) =>
        isIgnored || part <= 0 ? 0 : (double)part / whole * 100.0;

    // An export's negative sizes can make the whole nothing.
    private static string PercentageText(double percentage) =>
        $" {(double.IsInfinity(percentage) ? "+Inf" : GoOneDecimalText.Format(percentage)),5}%";

    private int ColumnsWidth(DirectoryBrowser browser) =>
        FlagWidth + SizeWidth + BarWidth
        + (options.ShowBarPercentage ? PercentageWidth : 0)
        + (browser.Columns.ShowItemCount ? ItemCountWidth + 1 + (options.ShowItemCountBar ? BarWidth : 0) : 0)
        + (browser.Columns.ShowModificationTime ? ModificationTimeText(default).Length : 0)
        + (browser.MarkedItems.Count > 0 ? NoMark.Length : 0);

    private void AppendSize(TaggedText text, ListingRow row, DirectoryBrowser browser, string numberTag)
    {
        (long part, long whole) = browser.Columns.ShowApparentSize
            ? (row.Item!.ApparentSize, browser.BarMaxima.ApparentSize)
            : (row.Item!.DiskUsage, browser.BarMaxima.DiskUsage);
        double percentage = Percentage(part, whole, row.IsIgnored);
        (string value, string unit) = SizeParts.Split(DiskSizeText.Format(part, options.SizeText));
        text.AppendTagged(numberTag).Append(value.PadLeft(SizeWidth - unit.Length)).AppendTagged(TuiTheme.PlainTag).Append(unit);
        text.Append(options.ShowBarPercentage ? PercentageText(percentage) : string.Empty).Append(Bar(percentage));
    }

    private void AppendOptionalColumns(TaggedText text, ListingRow row, DirectoryBrowser browser, string numberTag)
    {
        if (browser.Columns.ShowItemCount)
        {
            AppendItemCount(text, row, browser, numberTag);
        }

        if (browser.Columns.ShowModificationTime)
        {
            text.AppendTagged(numberTag).Append(ModificationTimeText(row.Item!.ModificationTime)).AppendTagged(TuiTheme.PlainTag);
        }
    }

    private void AppendItemCount(TaggedText text, ListingRow row, DirectoryBrowser browser, string numberTag)
    {
        long items = DiskItemOrder.DisplayedItemCount(row.Item!);
        string count = ItemCountText.Format(items);
        string digits = count.TrimEnd('k', 'M', 'G');
        string unit = count[digits.Length..];
        text.AppendTagged(numberTag).Append(digits.PadLeft(ItemCountWidth - unit.Length)).AppendTagged(TuiTheme.PlainTag).Append(unit + " ");
        if (options.ShowItemCountBar)
        {
            text.Append(Bar(Percentage(items, browser.BarMaxima.ItemCount, row.IsIgnored || browser.BarMaxima.ItemCount == 0)));
        }
    }

    private void AppendName(TaggedText text, DiskItem item, bool isScannedRoot, bool isOneColour)
    {
        string target = ShownTarget(item);
        if (target.Length > 0)
        {
            text.AppendTagged(isOneColour ? string.Empty : theme.LinkNameTag).Append(item.Name).AppendTagged(TuiTheme.PlainTag).Append(" -> " + target);
        }
        else if (isScannedRoot || item is DiskDirectory)
        {
            text.AppendTagged(isOneColour ? TuiTheme.BoldTag : theme.DirectoryNameTag).Append(DirectoryName(item, isScannedRoot));
        }
        else
        {
            text.Append(item.Name);
        }
    }

    // A chain from a scanned root starts with its absolute path, which takes no separator before it.
    private void AppendCollapsedName(TaggedText text, CollapsedPath collapsed, bool isScannedRoot, bool isOneColour) =>
        text.AppendTagged(isOneColour ? TuiTheme.BoldTag : theme.DirectoryNameTag).Append((isScannedRoot ? string.Empty : "/") + collapsed.Label);

    private string ShownTarget(DiskItem item) => options.ShowSymlinkTarget && item is DiskFile file ? file.SymlinkTarget : string.Empty;

    private static string DirectoryName(DiskItem item, bool isScannedRoot) => isScannedRoot ? item.FullPath : "/" + item.Name;

    private string Bar(double percentage)
    {
        int shown = (int)Math.Clamp(percentage, -LargestPercentage, LargestPercentage);
        return options.UseUnicodeBars ? UsageBar.Blocks(shown) : UsageBar.Hashes(shown);
    }

    private string ModificationTimeText(DateTimeOffset time) =>
        TimeZoneInfo.ConvertTime(time, options.TimeZone).ToString("yyyy'-'MM'-'dd HH':'mm':'ss' '", CultureInfo.InvariantCulture);
}

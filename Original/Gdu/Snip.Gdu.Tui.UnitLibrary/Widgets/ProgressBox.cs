using System.Globalization;
using Snip.Gdu.Report.Text;
using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Loading;
using Snip.Gdu.Tui.Screen;

namespace Snip.Gdu.Tui.Widgets;

/// <summary>The box that shows how far a scan is. gdu writes hints below the counts, which its box is too low to show.</summary>
/// <param name="theme">The colours.</param>
/// <param name="scan">The scan.</param>
/// <param name="sizeText">How sizes are written.</param>
/// <param name="elapsed">Tells how long the scan has run.</param>
internal sealed class ProgressBox(TuiTheme theme, ScanTreeLoad scan, TextListingOptions sizeText, Func<TimeSpan> elapsed) : IPage
{
    private const int BoxHeight = 8;

    /// <summary>Gets or sets a value indicating whether the scan has been told to stop.</summary>
    public bool IsStopping { get; set; }

    /// <inheritdoc/>
    public void Draw(ScreenBuffer screen)
    {
        int left = screen.Columns / 52;
        ScreenArea area = new((screen.Rows - BoxHeight) / 2, left, BoxHeight, (screen.Columns - left) * 50 / 51);
        BoxFrame.Draw(screen, area, theme.Box, theme.Box, hasFocus: false);
        BoxFrame.DrawTitle(screen, area, Title(), theme.BoxTitle);
        ScreenArea inside = area.Inside(3);
        foreach ((int index, StyledText line) in Text().Wrap(inside.Columns).Take(inside.Rows).Index())
        {
            screen.Put(inside.Row + index, inside.Column, line, inside.Columns);
        }
    }

    /// <inheritdoc/>
    public void Press(KeyPress key)
    {
        // The keys that act during a scan are the session's.
    }

    private string Title()
    {
        if (IsStopping)
        {
            return " Stopping scan... ";
        }

        return scan.RootCount > 1 ? $" Scanning {scan.Progress.RootNumber}/{scan.RootCount}... " : " Scanning... ";
    }

    private StyledText Text()
    {
        ScanProgress progress = scan.Progress;
        return new StyledText()
            .Append("Total items: ", theme.BoxText)
            .Append(progress.ItemCount.ToString("N0", CultureInfo.InvariantCulture), theme.ProgressNumber)
            .Append(", size: ", theme.BoxText)
            .Append(SizeParts.Split(DiskSizeText.Format(progress.DiskUsage, sizeText)).Number, theme.ProgressNumber)
            .Append(SizeParts.Split(DiskSizeText.Format(progress.DiskUsage, sizeText)).Unit + ", elapsed time: ", theme.BoxText)
            .Append(ElapsedTimeText.Format(elapsed()), theme.ProgressNumber);
    }
}

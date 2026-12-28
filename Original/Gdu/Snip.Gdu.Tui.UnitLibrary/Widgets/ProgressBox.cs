using System.Globalization;
using Snip.Gdu.Report.Text;
using Snip.Gdu.Tui.Devices;
using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Loading;
using Snip.Gdu.Tui.Screen;

namespace Snip.Gdu.Tui.Widgets;

/// <summary>
/// The box that shows how far a scan is. Tab shows what was found so far in its place (<see cref="ScanPreview"/>), Esc stops
/// the scan; q, Q and Ctrl+C are not the box's. gdu writes hints below the counts, which its box is too low to show.
/// </summary>
/// <param name="theme">The colours.</param>
/// <param name="scan">The scan.</param>
/// <param name="sizeText">How sizes are written.</param>
/// <param name="elapsed">Tells how long the scan has run.</param>
/// <param name="onTab">Called for Tab, gdu's preview.</param>
/// <param name="diskProgress">What shows the progress below the box when a disk is scanned, or <see langword="null"/>.</param>
internal sealed class ProgressBox(TuiTheme theme, ScanTreeLoad scan, TextListingOptions sizeText, Func<TimeSpan> elapsed, Action onTab, DiskScanProgress? diskProgress = null) : IPage
{
    private const int BoxHeight = 8;

    /// <summary>Gets the scan whose progress this shows.</summary>
    public ScanTreeLoad Scan => scan;

    /// <summary>Gets a value indicating whether the scan has been told to stop.</summary>
    public bool IsStopping { get; private set; }

    /// <summary>Tells the scan to stop and keep what it found.</summary>
    /// <returns>False when it had been told already.</returns>
    public bool Stop()
    {
        bool isFirst = !IsStopping;
        IsStopping = true;
        scan.Stop();
        return isFirst;
    }

    /// <inheritdoc/>
    public void Draw(ScreenBuffer screen)
    {
        // As in gdu, the preview stays behind the box once it has been left.
        scan.Preview?.Draw(screen);
        if (scan.Preview is not { IsShown: true })
        {
            DrawBox(screen);
        }
    }

    /// <inheritdoc/>
    public bool Press(KeyPress key) => scan.Preview is { IsShown: true } preview ? preview.Press(key) : PressOnBox(key);

    private void DrawBox(ScreenBuffer screen)
    {
        int left = screen.Columns / 52;
        int height = BoxHeight + (diskProgress is null ? 0 : DiskScanProgress.Rows);
        ScreenArea area = new((screen.Rows - height) / 2, left, BoxHeight, (screen.Columns - left) * 50 / 51);
        BoxFrame.Draw(screen, area, theme.Box, theme.Box, hasFocus: false);
        BoxFrame.DrawTitle(screen, area, Title(), theme.BoxTitle);
        ScreenArea inside = area.Inside(3);
        foreach ((int index, StyledText line) in Text().Wrap(inside.Columns).Take(inside.Rows).Index())
        {
            screen.Put(inside.Row + index, inside.Column, line, inside.Columns);
        }

        diskProgress?.Draw(screen, area with { Row = area.Row + BoxHeight, Rows = DiskScanProgress.Rows });
    }

    private bool PressOnBox(KeyPress key)
    {
        if (key.Kind == KeyKind.Escape)
        {
            Stop();
        }
        else if (key.Kind == KeyKind.Tab)
        {
            onTab();
        }

        return key.Kind != KeyKind.Interrupt && key.Character is not ('q' or 'Q');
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

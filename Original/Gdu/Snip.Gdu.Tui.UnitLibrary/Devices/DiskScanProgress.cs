using System.Globalization;
using Snip.Gdu.Tui.Loading;
using Snip.Gdu.Tui.Screen;
using Snip.Gdu.Tui.Widgets;

namespace Snip.Gdu.Tui.Devices;

/// <summary>How much of a disk's size its scan has found: the bar below the scan's box, and the terminal's own progress indicator.</summary>
/// <param name="theme">The colours.</param>
/// <param name="scan">The scan.</param>
/// <param name="size">The disk's size, above 0.</param>
/// <param name="writeError">Writes to standard error.</param>
internal sealed class DiskScanProgress(TuiTheme theme, ScanTreeLoad scan, long size, Action<string> writeError)
{
    /// <summary>The rows the bar takes, border included.</summary>
    public const int Rows = 3;

    private int? told;

    // Files that share blocks can add up to more than the disk holds.
    private int Percentage => (int)Int128.Clamp((Int128)scan.Progress.DiskUsage * 100 / size, 0, 100);

    /// <summary>Draws the bar.</summary>
    /// <param name="screen">The frame.</param>
    /// <param name="area">Where, border included.</param>
    public void Draw(ScreenBuffer screen, ScreenArea area)
    {
        BoxFrame.Draw(screen, area, theme.Box, theme.Box, hasFocus: false);
        BoxFrame.DrawTitle(screen, area, " Progress ", theme.BoxTitle);
        ScreenArea inside = area.Inside(1);
        string text = string.Create(CultureInfo.InvariantCulture, $" {Percentage,3}% ");
        int width = Math.Max(0, inside.Columns - text.Length);
        int filled = width * Percentage / 100;
        StyledText bar = new StyledText()
            .Append(new string('█', filled), theme.DiskProgress)
            .Append(new string('░', width - filled), theme.DiskProgressLeft)
            .Append(text, default);
        screen.Put(inside.Row, inside.Column, bar, inside.Columns);
    }

    /// <summary>Tells the terminal how far the scan is, when that has changed.</summary>
    public void TellTerminal()
    {
        int percentage = Percentage;
        if (percentage != told)
        {
            told = percentage;
            writeError(TerminalProgressIndicator.Show(percentage));
        }
    }

    /// <summary>Tells the terminal that the scan is over.</summary>
    public void End() => writeError(TerminalProgressIndicator.Clear);
}

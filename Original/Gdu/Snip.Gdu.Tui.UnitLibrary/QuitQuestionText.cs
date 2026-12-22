using Snip.Gdu.Tui.Widgets;

namespace Snip.Gdu.Tui;

/// <summary>gdu's questions before it quits and loses a scan of 3 seconds or more.</summary>
internal static class QuitQuestionText
{
    /// <summary>The question while a scan runs.</summary>
    /// <param name="scanning">How long it has run.</param>
    public static string DuringScan(TimeSpan scanning) =>
        $"A scan has been running for {ElapsedTimeText.Format(scanning)}.\n\nDo you really want to quit gdu and abandon it?";

    /// <summary>The question once the scan is over.</summary>
    /// <param name="scanned">How long it took.</param>
    /// <param name="canExport">Whether the export key works, which the last line names.</param>
    public static string AfterScan(TimeSpan scanned, bool canExport) =>
        $"Do you really want to quit gdu?\n\nThis scan took {ElapsedTimeText.Format(scanned)} and the results are not saved."
        + (canExport ? "\nChoose \"no\" and press Shift+E to export them first." : string.Empty);
}

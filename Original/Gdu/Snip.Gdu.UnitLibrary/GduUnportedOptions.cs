using Snip.Gdu.Options;
using Snip.Gdu.Storage;

namespace Snip.Gdu;

/// <summary>
/// The gdu options <c>snip disk</c> does not port yet, which answer through <c>NotYetPorted.Report</c>
/// (exit 2) at the point gdu would act on them (ADR-0132).
/// </summary>
internal static class GduUnportedOptions
{
    private static readonly Func<GduOptions, bool>[] AtStart =
    [
        options => options.WriteConfig,
        options => options.LogFile != "/dev/null",
    ];

    private static readonly Func<GduOptions, bool, bool>[] BeforeTheScan =
    [
        (options, _) => ScanDatabase.IsBadger(options.Db),
        (options, _) => options.ShowAnnexedSize && !options.ShowDisks,
        (options, windows) => options.ExclusiveSize && !windows && !options.ShowDisks,
        (options, _) => options.OutputFile.Length > 0 && ShapesTheExport(options),
    ];

    private static readonly Func<GduOptions, bool, bool>[] InTheTerminalUi =
    [
        (options, windows) => options.ShowDisks && !windows,
        (options, _) => options.Db.Length > 0,
        (options, _) => options.ArchiveBrowsing,
        (options, _) => options.Mouse,
        (options, _) => options.CollapsePath,
        (options, _) => options.ChangeCwd,
        (options, _) => options.BrowseParentDirs,
    ];

    /// <summary>
    /// Whether an option gdu acts on before it reads anything is set:
    /// <c>--write-config</c>, or a <c>--log-file</c> other than <c>/dev/null</c>.
    /// </summary>
    /// <param name="options">The parsed options.</param>
    public static bool StopsTheStart(GduOptions options) => AtStart.Any(isSet => isSet(options));

    /// <summary>
    /// Whether an option gdu acts on once the options are checked is set: a <c>--db</c> naming a
    /// BadgerDB database, <c>--show-annexed-size</c> or <c>--exclusive-size</c> off Windows (where gdu ignores it)
    /// unless the run lists disks, which measures no file, or an export cut by <c>--summarize</c>, <c>--top</c> or <c>--depth</c>.
    /// </summary>
    /// <param name="options">The parsed options.</param>
    /// <param name="windows">Whether the machine is Windows.</param>
    public static bool StopsTheRun(GduOptions options, bool windows) => BeforeTheScan.Any(isSet => isSet(options, windows));

    /// <summary>
    /// Whether an option the terminal UI does not follow yet is set, in a run that shows it: <c>--show-disks</c> off
    /// Windows (where gdu only prints an error), <c>--db</c>, <c>--archive-browsing</c>, <c>--mouse</c>, <c>--collapse-path</c>, <c>--change-cwd</c> or <c>--browse-parent-dirs</c>.
    /// </summary>
    /// <param name="options">The parsed options.</param>
    /// <param name="windows">Whether the machine is Windows.</param>
    public static bool StopsTheTerminalUi(GduOptions options, bool windows) => InTheTerminalUi.Any(isSet => isSet(options, windows));

    private static bool ShapesTheExport(GduOptions options) => options.Summarize || options.Top > 0 || options.Depth > 0;
}

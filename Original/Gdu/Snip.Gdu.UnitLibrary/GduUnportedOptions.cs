using Snip.Gdu.Options;

namespace Snip.Gdu;

/// <summary>
/// The gdu options <c>snip disk</c> does not port yet, which answer through <c>NotYetPorted.Report</c>
/// (exit 2) at the point gdu would act on them (ADR-0125).
/// </summary>
internal static class GduUnportedOptions
{
    private static readonly Func<GduOptions, bool>[] AtStart =
    [
        options => options.SelfUpdate,
        options => options.WriteConfig,
        options => options.LogFile != "/dev/null",
    ];

    private static readonly Func<GduOptions, bool, bool>[] BeforeTheScan =
    [
        (options, _) => options.Web,
        (options, _) => options.Db.Length > 0,
        (options, _) => options.ShowDisks,
        (options, _) => options.ArchiveBrowsing,
        (options, _) => options.EnableProfiling,
        (options, _) => options.ShowAnnexedSize,
        (options, windows) => options.ExclusiveSize && !windows,
        (options, _) => options.OutputFile.Length > 0 && ShapesTheExport(options),
    ];

    /// <summary>
    /// Whether an option gdu acts on before it reads anything is set: <c>--self-update</c>,
    /// <c>--write-config</c>, or a <c>--log-file</c> other than <c>/dev/null</c>.
    /// </summary>
    /// <param name="options">The parsed options.</param>
    public static bool StopsTheStart(GduOptions options) => AtStart.Any(isSet => isSet(options));

    /// <summary>
    /// Whether an option gdu acts on once the options are checked is set: the web UI, the database
    /// (<c>--db</c>, <c>--read-from-storage</c>), <c>--show-disks</c>, archive browsing,
    /// <c>--enable-profiling</c>, <c>--show-annexed-size</c>, <c>--exclusive-size</c> off Windows (where
    /// gdu ignores it), or an export cut by <c>--summarize</c>, <c>--top</c> or <c>--depth</c>.
    /// </summary>
    /// <param name="options">The parsed options.</param>
    /// <param name="windows">Whether the machine is Windows.</param>
    public static bool StopsTheRun(GduOptions options, bool windows) => BeforeTheScan.Any(isSet => isSet(options, windows));

    private static bool ShapesTheExport(GduOptions options) => options.Summarize || options.Top > 0 || options.Depth > 0;
}

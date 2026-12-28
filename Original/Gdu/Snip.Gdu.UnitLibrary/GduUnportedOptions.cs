using Snip.Gdu.Options;
using Snip.Gdu.Storage;

namespace Snip.Gdu;

/// <summary>
/// The gdu options <c>snip disk</c> does not port yet, which answer through <c>NotYetPorted.Report</c>
/// (exit 2) at the point gdu would act on them (ADR-0132).
/// </summary>
internal static class GduUnportedOptions
{
    /// <summary>
    /// Whether an option gdu acts on once the options are checked is set: a <c>--db</c> naming a BadgerDB database.
    /// </summary>
    /// <param name="options">The parsed options.</param>
    public static bool StopsTheRun(GduOptions options) => ScanDatabase.IsBadger(options.Db);
}

using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.DateTime;

/// <summary>
/// <c>unixepoch(time-value, modifier, ...)</c> (<c>lang_datefunc.html</c> section 1): the seconds since 1970-01-01
/// 00:00:00 UTC, an INTEGER, or a REAL with milliseconds with <c>subsec</c>.
/// </summary>
internal static class UnixepochFunction
{
    /// <summary>The function on a given clock.</summary>
    internal static IScalarFunction On(TimeProvider clock) => new SqlTimeFunction("unixepoch", clock, Show);

    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    internal static void Register() => SqlFunctionRegistry.BuiltIn.Add(On(TimeProvider.System));

    private static SqlValue Show(SqlTimeValue time) => time.ShowsMilliseconds
        ? SqlValue.FromReal(SqlTimeOutput.UnixSecondsWithFraction(time))
        : SqlValue.FromInteger(SqlTimeOutput.UnixSeconds(time));
}

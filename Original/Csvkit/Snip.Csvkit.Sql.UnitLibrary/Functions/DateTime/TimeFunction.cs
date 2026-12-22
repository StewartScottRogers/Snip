using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.DateTime;

/// <summary>
/// <c>time(time-value, modifier, ...)</c> (<c>lang_datefunc.html</c> section 1): the time as <c>HH:MM:SS</c>, or <c>HH:MM:SS.SSS</c> with <c>subsec</c>.
/// </summary>
internal static class TimeFunction
{
    /// <summary>The function on a given clock.</summary>
    internal static IScalarFunction On(TimeProvider clock) => new SqlTimeFunction("time", clock, time => SqlValue.FromText(SqlTimeOutput.Time(time)));

    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    internal static void Register() => SqlFunctionRegistry.BuiltIn.Add(On(TimeProvider.System));
}

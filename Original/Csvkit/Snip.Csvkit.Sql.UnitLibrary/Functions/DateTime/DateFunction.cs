using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.DateTime;

/// <summary>
/// <c>date(time-value, modifier, ...)</c> (<c>lang_datefunc.html</c> section 1): the date as <c>YYYY-MM-DD</c>.
/// </summary>
internal static class DateFunction
{
    /// <summary>The function on a given clock.</summary>
    internal static IScalarFunction On(TimeProvider clock) => new SqlTimeFunction("date", clock, time => SqlValue.FromText(SqlTimeOutput.Date(time)));

    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    internal static void Register() => SqlFunctionRegistry.BuiltIn.Add(On(TimeProvider.System));
}

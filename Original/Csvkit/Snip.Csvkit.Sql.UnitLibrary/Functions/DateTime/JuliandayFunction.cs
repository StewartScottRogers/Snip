using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.DateTime;

/// <summary>
/// <c>julianday(time-value, modifier, ...)</c> (<c>lang_datefunc.html</c> section 1): the fractional days since noon on -4713-11-24, a REAL.
/// </summary>
internal static class JuliandayFunction
{
    /// <summary>The function on a given clock.</summary>
    internal static IScalarFunction On(TimeProvider clock) => new SqlTimeFunction("julianday", clock, time => SqlValue.FromReal(SqlTimeOutput.JulianDay(time)));

    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    internal static void Register() => SqlFunctionRegistry.BuiltIn.Add(On(TimeProvider.System));
}

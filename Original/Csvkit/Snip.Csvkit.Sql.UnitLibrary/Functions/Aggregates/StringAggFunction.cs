using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Snip.Csvkit.Sql.Functions.Registry;

namespace Snip.Csvkit.Sql.Functions.Aggregates;

/// <summary>
/// <c>string_agg(X,Y)</c> (<c>lang_aggfunc.html</c>): an alias for <c>group_concat(X,Y)</c>; it always takes the separator.
/// See <see cref="SqlConcatenationFunction"/>.
/// </summary>
internal static class StringAggFunction
{
    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    [ModuleInitializer]
    internal static void Register() => SqlFunctionRegistry.BuiltIn.Add(new SqlConcatenationFunction("string_agg", 2));
}

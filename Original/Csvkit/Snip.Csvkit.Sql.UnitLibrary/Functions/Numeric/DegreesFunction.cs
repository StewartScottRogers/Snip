using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Snip.Csvkit.Sql.Functions.Registry;

namespace Snip.Csvkit.Sql.Functions.Numeric;

/// <summary>
/// <c>degrees(X)</c>: X converted from radians into degrees, as <c>X * (180 / pi)</c>: <c>degrees(0.1)</c> is 5.729577951308233 (observed). See <c>lang_mathfunc.html</c>.
/// </summary>
internal static class DegreesFunction
{
    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    internal static void Register()
    {
        SqlFunctionRegistry.BuiltIn.Add(new SqlMathFunction("degrees", radians => radians * (180.0 / Math.PI)));
    }
}

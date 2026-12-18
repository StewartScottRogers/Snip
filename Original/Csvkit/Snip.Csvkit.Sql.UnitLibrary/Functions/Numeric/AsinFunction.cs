using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Snip.Csvkit.Sql.Functions.Registry;

namespace Snip.Csvkit.Sql.Functions.Numeric;

/// <summary>
/// <c>asin(X)</c>: the arcsine of X, in radians; NULL outside [-1, 1]. See <c>lang_mathfunc.html</c>.
/// </summary>
internal static class AsinFunction
{
    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    internal static void Register()
    {
        SqlFunctionRegistry.BuiltIn.Add(new SqlMathFunction("asin", Math.Asin));
    }
}

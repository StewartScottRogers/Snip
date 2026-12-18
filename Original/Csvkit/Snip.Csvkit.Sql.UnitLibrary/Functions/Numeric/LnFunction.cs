using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Snip.Csvkit.Sql.Functions.Registry;

namespace Snip.Csvkit.Sql.Functions.Numeric;

/// <summary>
/// <c>ln(X)</c>: the natural logarithm of X; NULL when X is not above 0 (<c>ln(0)</c> is NULL, not <c>-Inf</c>, observed). See <c>lang_mathfunc.html</c>.
/// </summary>
internal static class LnFunction
{
    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    internal static void Register()
    {
        SqlFunctionRegistry.BuiltIn.Add(new SqlMathFunction("ln", SqlLogarithms.Natural));
    }
}

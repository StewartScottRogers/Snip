using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Snip.Csvkit.Sql.Functions.Registry;

namespace Snip.Csvkit.Sql.Functions.Numeric;

/// <summary>
/// <c>ceil(X)</c> and its alias ceiling(X): the first representable integer value greater than or equal to X. See <c>lang_mathfunc.html</c>.
/// </summary>
internal static class CeilFunction
{
    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    internal static void Register()
    {
        Func<double, double> ceiling = Math.Ceiling;
        SqlFunctionRegistry.BuiltIn.Add(new SqlWholeNumberMathFunction("ceil", ceiling));
        SqlFunctionRegistry.BuiltIn.Add(new SqlWholeNumberMathFunction("ceiling", ceiling));
    }
}

using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Snip.Csvkit.Sql.Functions.Registry;

namespace Snip.Csvkit.Sql.Functions.Numeric;

/// <summary>
/// <c>log10(X)</c>: the base-10 logarithm of X; NULL when X is not above 0. See <c>lang_mathfunc.html</c>.
/// </summary>
internal static class Log10Function
{
    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    internal static void Register()
    {
        SqlFunctionRegistry.BuiltIn.Add(new SqlMathFunction("log10", SqlLogarithms.Base10));
    }
}

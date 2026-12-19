using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Snip.Csvkit.Sql.Functions.Registry;

namespace Snip.Csvkit.Sql.Functions.Numeric;

/// <summary>
/// <c>log(X)</c> is the base-10 logarithm of X, and log(B,X) the base-B logarithm of X; NULL when X is not above 0 or B is not above 1 (observed). See <c>lang_mathfunc.html</c>.
/// </summary>
internal static class LogFunction
{
    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    internal static void Register()
    {
        SqlFunctionRegistry.BuiltIn.Add(new SqlMathFunction("log", SqlLogarithms.Base10));
        SqlFunctionRegistry.BuiltIn.Add(new SqlBinaryMathFunction("log", SqlLogarithms.OfBase));
    }
}

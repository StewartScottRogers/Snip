using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Snip.Csvkit.Sql.Functions.Registry;

namespace Snip.Csvkit.Sql.Functions.Numeric;

/// <summary>
/// <c>pow(X,Y)</c> and its alias power(X,Y): X raised to the power Y. See <c>lang_mathfunc.html</c>.
/// </summary>
internal static class PowFunction
{
    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    internal static void Register()
    {
        Func<double, double, double> power = Math.Pow;
        SqlFunctionRegistry.BuiltIn.Add(new SqlBinaryMathFunction("pow", power));
        SqlFunctionRegistry.BuiltIn.Add(new SqlBinaryMathFunction("power", power));
    }
}

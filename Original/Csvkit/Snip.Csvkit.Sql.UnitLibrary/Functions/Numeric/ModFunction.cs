using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Snip.Csvkit.Sql.Functions.Registry;

namespace Snip.Csvkit.Sql.Functions.Numeric;

/// <summary>
/// <c>mod(X,Y)</c>: the remainder after dividing X by Y, as the <c>%</c> operator but for non-integer arguments too; a REAL with the sign of X, NULL when Y is 0 (observed). See <c>lang_mathfunc.html</c>.
/// </summary>
internal static class ModFunction
{
    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    internal static void Register()
    {
        SqlFunctionRegistry.BuiltIn.Add(new SqlBinaryMathFunction("mod", (dividend, divisor) => dividend % divisor));
    }
}

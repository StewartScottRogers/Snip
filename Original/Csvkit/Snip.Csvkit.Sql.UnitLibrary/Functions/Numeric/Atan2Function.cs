using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Snip.Csvkit.Sql.Functions.Registry;

namespace Snip.Csvkit.Sql.Functions.Numeric;

/// <summary>
/// <c>atan2(Y,X)</c>: the arctangent of Y/X in radians, in the quadrant the signs of X and Y give. See <c>lang_mathfunc.html</c>.
/// </summary>
internal static class Atan2Function
{
    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    internal static void Register()
    {
        SqlFunctionRegistry.BuiltIn.Add(new SqlBinaryMathFunction("atan2", Math.Atan2));
    }
}

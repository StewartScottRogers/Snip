using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Snip.Csvkit.Sql.Functions.Registry;

namespace Snip.Csvkit.Sql.Functions.Numeric;

/// <summary>
/// <c>radians(X)</c>: X converted from degrees into radians, as <c>X * pi / 180</c>. See <c>lang_mathfunc.html</c>.
/// </summary>
internal static class RadiansFunction
{
    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    internal static void Register()
    {
        SqlFunctionRegistry.BuiltIn.Add(new SqlMathFunction("radians", degrees => degrees * Math.PI / 180.0));
    }
}

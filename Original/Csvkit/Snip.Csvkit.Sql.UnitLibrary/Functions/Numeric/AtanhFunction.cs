using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Snip.Csvkit.Sql.Functions.Registry;

namespace Snip.Csvkit.Sql.Functions.Numeric;

/// <summary>
/// <c>atanh(X)</c>: the hyperbolic arctangent of X; <c>atanh(1)</c> is <c>Inf</c> and NULL outside [-1, 1] (observed). See <c>lang_mathfunc.html</c>.
/// </summary>
internal static class AtanhFunction
{
    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    internal static void Register()
    {
        SqlFunctionRegistry.BuiltIn.Add(new SqlMathFunction("atanh", Math.Atanh));
    }
}

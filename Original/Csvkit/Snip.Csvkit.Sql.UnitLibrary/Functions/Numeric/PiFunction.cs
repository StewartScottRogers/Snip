using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Numeric;

/// <summary>
/// <c>pi()</c>: the IEEE 754 double closest to pi, 3.141592653589793115997963468544185161590576171875
/// (<c>lang_mathfunc.html</c>).
/// </summary>
internal sealed class PiFunction : IScalarFunction
{
    /// <inheritdoc/>
    public string Name => "pi";

    /// <inheritdoc/>
    public int ArgumentCount => 0;

    /// <inheritdoc/>
    public SqlValue Invoke(IReadOnlyList<SqlValue> arguments) => SqlValue.FromReal(Math.PI);

    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    internal static void Register() => SqlFunctionRegistry.BuiltIn.Add(new PiFunction());
}

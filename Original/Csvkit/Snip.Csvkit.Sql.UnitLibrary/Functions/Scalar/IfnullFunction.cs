using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Scalar;

/// <summary>
/// <c>ifnull(X,Y)</c> (<c>lang_corefunc.html</c>): a copy of its first non-NULL argument, or NULL if both are NULL; the
/// same as <c>coalesce()</c> with two arguments.
/// </summary>
internal sealed class IfnullFunction : IScalarFunction
{
    /// <inheritdoc/>
    public string Name => "ifnull";

    /// <inheritdoc/>
    public int ArgumentCount => 2;

    /// <inheritdoc/>
    public SqlValue Invoke(IReadOnlyList<SqlValue> arguments) => arguments[0].IsNull ? arguments[1] : arguments[0];

    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    internal static void Register() => SqlFunctionRegistry.BuiltIn.Add(new IfnullFunction());
}

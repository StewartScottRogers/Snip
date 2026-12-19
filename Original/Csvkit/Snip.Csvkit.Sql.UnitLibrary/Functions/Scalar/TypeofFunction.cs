using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Scalar;

/// <summary>
/// <c>typeof(X)</c> (<c>lang_corefunc.html</c>): the datatype of X, one of <c>null</c>, <c>integer</c>, <c>real</c>,
/// <c>text</c> or <c>blob</c>.
/// </summary>
internal sealed class TypeofFunction : IScalarFunction
{
    /// <inheritdoc/>
    public string Name => "typeof";

    /// <inheritdoc/>
    public int ArgumentCount => 1;

    /// <inheritdoc/>
    public SqlValue Invoke(IReadOnlyList<SqlValue> arguments) => SqlValue.FromText(arguments[0].ToString());

    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    internal static void Register() => SqlFunctionRegistry.BuiltIn.Add(new TypeofFunction());
}

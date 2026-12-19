using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Scalar;

/// <summary>
/// The scalar <c>max(X,Y,...)</c> (<c>lang_corefunc.html</c>): the argument with the greatest value, or NULL if any
/// argument is NULL; at least two arguments, as <c>max(X)</c> is the aggregate. <see cref="SqlExtremeArgument"/>
/// compares them.
/// </summary>
internal sealed class ScalarMaxFunction : IScalarFunction
{
    /// <inheritdoc/>
    public string Name => "max";

    /// <inheritdoc/>
    public int ArgumentCount => SqlFunctionRegistry.AnyArgumentCount;

    /// <inheritdoc/>
    public SqlValue Invoke(IReadOnlyList<SqlValue> arguments) => SqlExtremeArgument.Choose(Name, arguments, comparison => comparison < 0);

    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    internal static void Register() => SqlFunctionRegistry.BuiltIn.Add(new ScalarMaxFunction());
}

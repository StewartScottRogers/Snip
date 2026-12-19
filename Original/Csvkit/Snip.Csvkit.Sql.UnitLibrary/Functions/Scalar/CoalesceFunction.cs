using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Scalar;

/// <summary>
/// <c>coalesce(X,Y,...)</c> (<c>lang_corefunc.html</c>): a copy of its first non-NULL argument, or NULL if all arguments
/// are NULL. It must have at least 2 arguments. SQLite stops evaluating at the first non-NULL argument; here every
/// argument is evaluated first, so an error in a later one is still raised.
/// </summary>
internal sealed class CoalesceFunction : IScalarFunction
{
    /// <inheritdoc/>
    public string Name => "coalesce";

    /// <inheritdoc/>
    public int ArgumentCount => SqlFunctionRegistry.AnyArgumentCount;

    /// <inheritdoc/>
    public SqlValue Invoke(IReadOnlyList<SqlValue> arguments)
    {
        SqlScalarArguments.RequireAtLeast(Name, arguments, 2);
        return arguments.FirstOrDefault(argument => !argument.IsNull) ?? SqlValue.Null;
    }

    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    internal static void Register() => SqlFunctionRegistry.BuiltIn.Add(new CoalesceFunction());
}

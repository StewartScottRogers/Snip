using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Snip.Csvkit.Sql.Evaluation;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Scalar;

/// <summary>
/// <c>glob(X,Y)</c> (<c>lang_corefunc.html</c>): <c>Y GLOB X</c>, the pattern first, so 1 or 0
/// (<see cref="SqlGlobPattern"/> matches, case sensitive); NULL when either argument is NULL.
/// </summary>
internal sealed class GlobFunction : IScalarFunction
{
    /// <inheritdoc/>
    public string Name => "glob";

    /// <inheritdoc/>
    public int ArgumentCount => 2;

    /// <inheritdoc/>
    public SqlValue Invoke(IReadOnlyList<SqlValue> arguments) =>
        SqlScalarArguments.AnyNull(arguments)
            ? SqlValue.Null
            : SqlTruth.ToValue(SqlGlobPattern.IsMatch(SqlScalarArguments.ToText(arguments[1]), SqlScalarArguments.ToText(arguments[0])));

    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    internal static void Register() => SqlFunctionRegistry.BuiltIn.Add(new GlobFunction());
}

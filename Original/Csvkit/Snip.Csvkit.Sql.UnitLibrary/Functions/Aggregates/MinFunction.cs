using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Aggregates;

/// <summary>
/// The aggregate <c>min(X)</c> (<c>lang_aggfunc.html</c>): the minimum non-NULL value of all values in the group, the first an ORDER BY on the column would return; NULL if and only if there are no non-NULL
/// values. The scalar <c>min(X,Y,...)</c> of several arguments is a different function.
/// </summary>
internal sealed class MinFunction : ICollatingAggregateFunction
{
    /// <inheritdoc/>
    public string Name => "min";

    /// <inheritdoc/>
    public int ArgumentCount => 1;

    /// <inheritdoc/>
    public ISqlAggregateAccumulator Start() => Start(SqlCollations.Binary);

    /// <inheritdoc/>
    public ISqlAggregateAccumulator Start(SqlCollation collation) =>
        new SqlExtremeValueAccumulator(new SqlValueComparer(collation), -1);

    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    [ModuleInitializer]
    internal static void Register() => SqlFunctionRegistry.BuiltIn.Add(new MinFunction());
}

using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Aggregates;

/// <summary>
/// <c>sum(X)</c> (<c>lang_aggfunc.html</c>): the sum of the non-NULL values: NULL when there are none, an INTEGER when every input is an integer, otherwise a REAL. An integer sum that overflows 64 bits at any point is an <c>integer overflow</c> error, unless any input was not an integer. Inputs are read by <see cref="SqlSummation"/>.
/// </summary>
internal sealed class SumFunction : IAggregateFunction
{
    /// <inheritdoc/>
    public string Name => "sum";

    /// <inheritdoc/>
    public int ArgumentCount => 1;

    /// <inheritdoc/>
    public ISqlAggregateAccumulator Start() => new SummationAccumulator(summation => summation.Sum());

    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    [ModuleInitializer]
    internal static void Register() => SqlFunctionRegistry.BuiltIn.Add(new SumFunction());
}

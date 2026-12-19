using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Aggregates;

/// <summary>
/// <c>avg(X)</c> (<c>lang_aggfunc.html</c>): <c>total(X)/count(X)</c>, always a REAL, NULL when there are no non-NULL values; text and blobs that do not look like numbers count as 0. Inputs are read by <see cref="SqlSummation"/>.
/// </summary>
internal sealed class AvgFunction : IAggregateFunction
{
    /// <inheritdoc/>
    public string Name => "avg";

    /// <inheritdoc/>
    public int ArgumentCount => 1;

    /// <inheritdoc/>
    public ISqlAggregateAccumulator Start() => new SummationAccumulator(summation => summation.Count == 0 ? SqlValue.Null : SqlValue.FromReal(summation.RealSum / summation.Count));

    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    [ModuleInitializer]
    internal static void Register() => SqlFunctionRegistry.BuiltIn.Add(new AvgFunction());
}

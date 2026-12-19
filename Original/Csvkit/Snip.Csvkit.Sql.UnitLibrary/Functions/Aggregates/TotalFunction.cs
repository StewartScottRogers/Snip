using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Aggregates;

/// <summary>
/// <c>total(X)</c> (<c>lang_aggfunc.html</c>): the sum of the non-NULL values as a REAL, <c>0.0</c> when there are none; it never overflows. Inputs are read by <see cref="SqlSummation"/>.
/// </summary>
internal sealed class TotalFunction : IAggregateFunction
{
    /// <inheritdoc/>
    public string Name => "total";

    /// <inheritdoc/>
    public int ArgumentCount => 1;

    /// <inheritdoc/>
    public ISqlAggregateAccumulator Start() => new SummationAccumulator(summation => SqlValue.FromReal(summation.RealSum));

    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    [ModuleInitializer]
    internal static void Register() => SqlFunctionRegistry.BuiltIn.Add(new TotalFunction());
}

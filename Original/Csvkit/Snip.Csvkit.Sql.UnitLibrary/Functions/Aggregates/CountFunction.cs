using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Aggregates;

/// <summary>
/// <c>count(X)</c> and <c>count(*)</c> (<c>lang_aggfunc.html</c>): the INTEGER number of times X is not NULL in a group,
/// or, with no arguments, the number of rows in the group. The parser passes <c>count(*)</c> as a call with no arguments.
/// </summary>
/// <param name="argumentCount">0 for <c>count(*)</c>, 1 for <c>count(X)</c>.</param>
internal sealed class CountFunction(int argumentCount) : IAggregateFunction
{
    /// <inheritdoc/>
    public string Name => "count";

    /// <inheritdoc/>
    public int ArgumentCount => argumentCount;

    /// <inheritdoc/>
    public ISqlAggregateAccumulator Start() => new RowCounter();

    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    [ModuleInitializer]
    internal static void Register()
    {
        SqlFunctionRegistry.BuiltIn.Add(new CountFunction(0));
        SqlFunctionRegistry.BuiltIn.Add(new CountFunction(1));
    }

    private sealed class RowCounter : ISqlAggregateAccumulator
    {
        private long rows;

        public void Step(IReadOnlyList<SqlValue> arguments)
        {
            if (arguments.Count == 0 || !arguments[0].IsNull)
            {
                rows++;
            }
        }

        public SqlValue Finish() => SqlValue.FromInteger(rows);
    }
}

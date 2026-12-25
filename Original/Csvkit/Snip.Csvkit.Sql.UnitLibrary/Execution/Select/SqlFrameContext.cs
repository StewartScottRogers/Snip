using Snip.Csvkit.Sql.Evaluation;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>What a row of a select core resolves its names against.</summary>
/// <param name="Executor">The executor, for subqueries, parameters and the statement's time.</param>
/// <param name="Relation">The FROM clause's sources.</param>
/// <param name="Outer">The row of the statement this one is a subquery of, or null.</param>
internal sealed record SqlFrameContext(SqlSelectExecutor Executor, SqlRelation Relation, ISqlEvaluationScope? Outer)
{
    /// <summary>
    /// The result columns' aliases, which WHERE, ON and ORDER BY reach after the sources' columns (observed, sqlite3
    /// 3.50.4: <c>SELECT a+1 AS x FROM t WHERE x &gt; 2</c>); null where they are out of reach, in the result columns.
    /// </summary>
    internal IReadOnlyList<SqlAlias>? Aliases { get; init; }

    /// <summary>True while names are only checked, before any row is read: a found column then reads as NULL.</summary>
    internal bool ResolvesOnly { get; init; }

    /// <summary>Called when a name is found in the outer row, but for a trigger's <c>OLD</c> and <c>NEW</c>, which a statement never changes; or null.</summary>
    internal Action? OuterRead { get; init; }
}

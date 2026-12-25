using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Evaluation;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>
/// A select core made ready to run: its FROM clause read, every name checked and every clause planned, before any row
/// is read, so an error comes out over an empty table too. Names are checked in the order SQLite checks them (observed,
/// sqlite3 3.50.4): the FROM clause, LIMIT, OFFSET, the result columns, WHERE, each ON, HAVING, ORDER BY; the grouping
/// stage checks GROUP BY after them.
/// </summary>
internal sealed class SqlCorePlan
{
    /// <summary>The error for a core that groups when no grouping stage is plugged in.</summary>
    internal const string GroupingNotSupported = "GROUP BY, HAVING and aggregate functions are not supported yet";

    /// <summary>The error for a HAVING in a core with neither GROUP BY nor an aggregate result column (observed).</summary>
    internal const string HavingWithoutAggregate = "HAVING clause on a non-aggregate query";

    private SqlCorePlan(SqlSelectCore core, IReadOnlyList<SqlOrderingTerm> orderBy, SqlRelation relation, SqlJoinPlan joins, SqlFrameContext sources)
    {
        Core = core;
        OrderBy = orderBy;
        Relation = relation;
        Joins = joins;
        Sources = sources;
        Filters = sources with { Aliases = SqlProjection.AliasesOf(core.Columns) };
        NoSources = new SqlSelectFrame(new SqlFrameContext(sources.Executor, SqlRelation.Empty, sources.Outer), []);
    }

    /// <summary>The select core.</summary>
    internal SqlSelectCore Core { get; }

    /// <summary>The statement's ORDER BY terms as written.</summary>
    internal IReadOnlyList<SqlOrderingTerm> OrderBy { get; }

    /// <summary>The FROM clause's shape.</summary>
    internal SqlRelation Relation { get; }

    /// <summary>The FROM clause's rows.</summary>
    internal SqlJoinPlan Joins { get; }

    /// <summary>Where the result columns resolve: the FROM columns, then the outer statement.</summary>
    internal SqlFrameContext Sources { get; }

    /// <summary>Where WHERE, ON, HAVING and ORDER BY resolve: the FROM columns, the aliases, then the outer statement.</summary>
    internal SqlFrameContext Filters { get; }

    /// <summary>Where LIMIT and OFFSET resolve: no FROM column, only the outer statement.</summary>
    internal SqlSelectFrame NoSources { get; }

    /// <summary>The result columns.</summary>
    internal SqlProjection Projection { get; private set; } = null!;

    /// <summary>The ORDER BY.</summary>
    internal SqlOrdering Ordering { get; private set; } = null!;

    /// <summary>The DISTINCT, or null.</summary>
    internal SqlDistinctRows? Distinct { get; private set; }

    /// <summary>Whether the result rows are those of the FROM clause or the groups, in their order: with neither DISTINCT nor ORDER BY.</summary>
    internal bool KeepsEveryRowInOrder => Distinct is null && Ordering.IsEmpty;

    /// <summary>The grouping stage, or null when the core does not group.</summary>
    internal ISqlGroupingStage? Grouping { get; private set; }

    /// <summary>Reads the FROM clause and plans every clause of the core.</summary>
    /// <exception cref="SqlException">A table, name, function or collation is unknown, or the core groups and no stage can.</exception>
    internal static SqlCorePlan Make(SqlSelectCore core, SqlSelectStatement statement, SqlSelectExecutor executor, ISqlEvaluationScope? outer)
    {
        bool readsRowIds = core.From is not null && SqlRowIdNames.AreWrittenIn(core, statement.OrderBy);
        (SqlRelation relation, SqlJoinPlan joins) = new SqlFromCompiler(executor, outer, readsRowIds).Compile(core.From);
        SqlCorePlan plan = new(core, statement.OrderBy, relation, joins, new SqlFrameContext(executor, relation, outer));
        plan.Check(statement.Limit, statement.Offset);
        return plan;
    }

    // A core is an aggregate query when it has GROUP BY or an aggregate result column (lang_select.html section 2);
    // a HAVING or an aggregate ORDER BY term in any other core is an error (observed, sqlite3 3.50.4).
    private void Check(SqlExpression? limit, SqlExpression? offset)
    {
        SqlReferenceCheck check = Sources.Executor.NewReferenceCheck();
        SqlSelectFrame limits = NoSources.In(NoSources.Context with { ResolvesOnly = true });
        check.Check(limit, limits, aggregatesAllowed: false);
        check.Check(offset, limits, aggregatesAllowed: false);
        Projection = SqlProjection.Plan(Core.Columns, ResolverIn(Sources), check);
        bool groups = Core.GroupBy.Count > 0 || check.SawAggregate;
        RequireAggregateQueryForHaving(groups);
        SqlSelectFrame filters = ResolverIn(Filters);
        CheckFilters(check, filters);
        CheckGroupByForCorrelation(check, filters);
        Ordering = SqlOrdering.Plan(OrderBy, Projection, filters, check);
        RequireAggregateQueryForAggregates(groups, check);
        Distinct = Core.IsDistinct ? new SqlDistinctRows([.. Projection.Columns.Select(ComparerOf)]) : null;
        Grouping = groups ? Sources.Executor.Environment.Grouping ?? throw new SqlException(GroupingNotSupported) : null;
    }

    private void RequireAggregateQueryForHaving(bool groups)
    {
        if (Core.Having is not null && !groups)
        {
            throw new SqlException(HavingWithoutAggregate);
        }
    }

    private static void RequireAggregateQueryForAggregates(bool groups, SqlReferenceCheck check)
    {
        if (!groups && check.SawAggregate)
        {
            throw new SqlException($"misuse of aggregate: {check.LastAggregate!.Name}()");
        }
    }

    private void CheckFilters(SqlReferenceCheck check, SqlSelectFrame filters)
    {
        foreach (SqlExpression condition in new[] { Core.Where }.OfType<SqlExpression>().Concat(Joins.Conditions()))
        {
            check.Check(condition, filters, aggregatesAllowed: false);
        }

        check.Check(Core.Having, filters, aggregatesAllowed: true);
    }

    // Where the core is only planned, the grouping stage, which checks these names, does not run.
    private void CheckGroupByForCorrelation(SqlReferenceCheck check, SqlSelectFrame filters)
    {
        foreach (SqlExpression term in Sources.Executor.Environment.Correlation is null ? [] : Core.GroupBy)
        {
            check.Check(term, filters, aggregatesAllowed: false);
        }
    }

    private static SqlValueComparer ComparerOf(SqlSelectedColumn column) => new(column.FindCollation() ?? SqlCollations.Binary);

    private SqlSelectFrame ResolverIn(SqlFrameContext context) => new(context with { ResolvesOnly = true }, Relation.NullRow());
}

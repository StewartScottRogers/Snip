using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Evaluation;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>
/// A select core made ready to run: its FROM clause read, every name checked and every clause planned, before any row
/// is read, so an error comes out over an empty table too. Names are checked in the order SQLite checks them (observed,
/// sqlite3 3.50.4): the FROM clause, LIMIT, OFFSET, the result columns, WHERE, each ON, ORDER BY.
/// </summary>
internal sealed class SqlCorePlan
{
    /// <summary>The error for a core that groups when no grouping stage is plugged in.</summary>
    internal const string GroupingNotSupported = "GROUP BY, HAVING and aggregate functions are not supported yet";

    private SqlCorePlan(SqlSelectCore core, SqlRelation relation, SqlJoinPlan joins, SqlFrameContext sources)
    {
        Core = core;
        Relation = relation;
        Joins = joins;
        Sources = sources;
        Filters = sources with { Aliases = SqlProjection.AliasesOf(core.Columns) };
        NoSources = new SqlSelectFrame(new SqlFrameContext(sources.Executor, SqlRelation.Empty, sources.Outer), []);
    }

    /// <summary>The select core.</summary>
    internal SqlSelectCore Core { get; }

    /// <summary>The FROM clause's shape.</summary>
    internal SqlRelation Relation { get; }

    /// <summary>The FROM clause's rows.</summary>
    internal SqlJoinPlan Joins { get; }

    /// <summary>Where the result columns resolve: the FROM columns, then the outer statement.</summary>
    internal SqlFrameContext Sources { get; }

    /// <summary>Where WHERE, ON and ORDER BY resolve: the FROM columns, the aliases, then the outer statement.</summary>
    internal SqlFrameContext Filters { get; }

    /// <summary>Where LIMIT and OFFSET resolve: no FROM column, only the outer statement.</summary>
    internal SqlSelectFrame NoSources { get; }

    /// <summary>The result columns.</summary>
    internal SqlProjection Projection { get; private set; } = null!;

    /// <summary>The ORDER BY.</summary>
    internal SqlOrdering Ordering { get; private set; } = null!;

    /// <summary>The DISTINCT, or null.</summary>
    internal SqlDistinctRows? Distinct { get; private set; }

    /// <summary>The grouping stage, or null when the core does not group.</summary>
    internal ISqlGroupingStage? Grouping { get; private set; }

    /// <summary>Reads the FROM clause and plans every clause of the core.</summary>
    /// <exception cref="SqlException">A table, name, function or collation is unknown, or the core groups and no stage can.</exception>
    internal static SqlCorePlan Make(SqlSelectCore core, SqlSelectStatement statement, SqlSelectExecutor executor, ISqlEvaluationScope? outer)
    {
        (SqlRelation relation, SqlJoinPlan joins) = new SqlFromCompiler(executor, outer).Compile(core.From);
        SqlCorePlan plan = new(core, relation, joins, new SqlFrameContext(executor, relation, outer));
        plan.Check(statement.OrderBy, statement.Limit, statement.Offset);
        return plan;
    }

    private void Check(IReadOnlyList<SqlOrderingTerm> orderBy, SqlExpression? limit, SqlExpression? offset)
    {
        SqlReferenceCheck check = new(Sources.Executor.Environment.Functions);
        SqlSelectFrame limits = NoSources.In(NoSources.Context with { ResolvesOnly = true });
        check.Check(limit, limits, aggregatesAllowed: false);
        check.Check(offset, limits, aggregatesAllowed: false);
        Projection = SqlProjection.Plan(Core.Columns, ResolverIn(Sources), check);
        SqlSelectFrame filters = ResolverIn(Filters);
        foreach (SqlExpression condition in new[] { Core.Where }.OfType<SqlExpression>().Concat(Joins.Conditions()))
        {
            check.Check(condition, filters, aggregatesAllowed: false);
        }

        Ordering = SqlOrdering.Plan(orderBy, Projection, filters, check);
        Distinct = Core.IsDistinct ? new SqlDistinctRows([.. Projection.Columns.Select(ComparerOf)]) : null;
        Grouping = Groups(check) ? Sources.Executor.Environment.Grouping ?? throw new SqlException(GroupingNotSupported) : null;
    }

    private bool Groups(SqlReferenceCheck check) => Core.GroupBy.Count > 0 || Core.Having is not null || check.SawAggregate;

    private static SqlValueComparer ComparerOf(SqlSelectedColumn column) => new(column.FindCollation() ?? SqlCollations.Binary);

    private SqlSelectFrame ResolverIn(SqlFrameContext context) => new(context with { ResolvesOnly = true }, Relation.NullRow());
}

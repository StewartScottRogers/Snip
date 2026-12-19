using System.Globalization;
using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Evaluation;
using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Grouping;

/// <summary>
/// A GROUP BY clause (<c>lang_select.html</c> section 2.4), its terms read as ORDER BY reads them: past any COLLATE, an
/// integer names a result column by its ordinal (<c>Nth GROUP BY term out of range - should be between 1 and N</c>); a
/// bare name that no FROM column has but a result column's alias does names that column; anything else is an
/// expression. No term may be or name an aggregate: <c>aggregate functions are not allowed in the GROUP BY clause</c>.
/// Rows are grouped when every term's values are equal under its collation (the term's COLLATE, else the named result
/// column's, else the column the expression is, else BINARY), NULLs equal to each other and <c>1</c> to <c>1.0</c> but
/// not to <c>'1'</c>; groups come out in the order of their values, rows in scan order (observed, sqlite3 3.50.4).
/// </summary>
internal sealed class SqlGroupByPlan : IComparer<SqlValue[]>
{
    private const string AggregateInGroupBy = "aggregate functions are not allowed in the GROUP BY clause";

    private readonly IReadOnlyList<SqlGroupKey> keys;

    private SqlGroupByPlan(IReadOnlyList<SqlGroupKey> keys) => this.keys = keys;

    /// <summary>Plans the GROUP BY terms, checking their names.</summary>
    /// <param name="core">The select core.</param>
    /// <param name="resolver">A frame of the core's WHERE scope that only resolves names.</param>
    /// <exception cref="SqlException">A name is unknown, an ordinal is out of range, or a term is an aggregate.</exception>
    internal static SqlGroupByPlan Make(SqlSelectCore core, SqlSelectFrame resolver)
    {
        SqlSelectFrame sources = resolver.In(resolver.Context with { Aliases = null });
        SqlProjection projection = SqlProjection.Plan(core.Columns, sources, new SqlReferenceCheck(resolver.Context.Executor.Environment.Functions));
        return new SqlGroupByPlan([.. core.GroupBy.Select((term, index) => KeyOf(term, index + 1, projection, resolver))]);
    }

    /// <summary>The rows in groups: rows with equal values together, in scan order, the groups in their values' order.</summary>
    internal IEnumerable<IReadOnlyList<SqlSelectFrame>> Partition(IReadOnlyList<SqlSelectFrame> rows)
    {
        List<(SqlSelectFrame Row, SqlValue[] Values)> keyed = [.. rows.Select(row => (row, keys.Select(key => key.ValueOf(row)).ToArray()))];
        List<SqlSelectFrame> group = [];
        SqlValue[]? previous = null;
        foreach ((SqlSelectFrame row, SqlValue[] values) in keyed.OrderBy(pair => pair.Values, this))
        {
            if (previous is not null && Compare(previous, values) != 0)
            {
                yield return group;
                group = [];
            }

            group.Add(row);
            previous = values;
        }

        if (group.Count > 0)
        {
            yield return group;
        }
    }

    /// <inheritdoc/>
    public int Compare(SqlValue[]? x, SqlValue[]? y)
    {
        ArgumentNullException.ThrowIfNull(x);
        ArgumentNullException.ThrowIfNull(y);
        for (int index = 0; index < keys.Count; index++)
        {
            int order = keys[index].Comparer.Compare(x[index], y[index]);
            if (order != 0)
            {
                return order;
            }
        }

        return 0;
    }

    private static SqlGroupKey KeyOf(SqlExpression term, int position, SqlProjection projection, SqlSelectFrame resolver)
    {
        SqlExpression bare = SqlColumnNames.WithoutCollate(term);
        string? explicitName = SqlComparisonCollation.ExplicitName(term);
        SqlProjectionItem? item = ItemNamedBy(bare, position, projection, resolver);
        return item is null ? ExpressionKey(term, bare, explicitName, resolver) : ResultColumnKey(item, explicitName, resolver);
    }

    private static SqlProjectionItem? ItemNamedBy(SqlExpression bare, int position, SqlProjection projection, SqlSelectFrame resolver) =>
        SqlOrdering.SmallIntegerOf(bare, resolver) is int ordinal
            ? ItemAt(ordinal, position, projection)
            : ItemAliasedAs(bare, projection, resolver);

    private static SqlProjectionItem ItemAt(int ordinal, int position, SqlProjection projection) =>
        ordinal >= 1 && ordinal <= projection.Count
            ? projection.Items[ordinal - 1]
            : throw new SqlException(string.Create(CultureInfo.InvariantCulture, $"{SqlOrdinals.Of(position)} GROUP BY term out of range - should be between 1 and {projection.Count}"));

    // A bare name no FROM column has, but an alias has.
    private static SqlProjectionItem? ItemAliasedAs(SqlExpression bare, SqlProjection projection, SqlSelectFrame resolver)
    {
        int? index = bare is SqlColumnExpression { Schema: null, Table: null } column && resolver.Context.Relation.Find(column) is null
            ? projection.IndexOfAlias(column.Name)
            : null;
        return index is int found ? projection.Items[found] : null;
    }

    private static SqlGroupKey ResultColumnKey(SqlProjectionItem item, string? explicitName, SqlSelectFrame resolver)
    {
        SqlCollation collation = explicitName is not null ? SqlCollations.Find(explicitName) : item.Output.FindCollation() ?? SqlCollations.Binary;
        if (item.Column is SqlBoundColumn column)
        {
            return new SqlGroupKey(row => column.ValueIn(row.Row), new SqlValueComparer(collation));
        }

        SqlExpression expression = item.Expression!;
        RequireNoAggregate(expression, resolver.In(resolver.Context with { Aliases = null }));
        SqlExpressionEvaluator evaluator = resolver.Context.Executor.Evaluator;
        return new SqlGroupKey(row => evaluator.Evaluate(expression, row.In(row.Context with { Aliases = null })), new SqlValueComparer(collation));
    }

    private static SqlGroupKey ExpressionKey(SqlExpression term, SqlExpression bare, string? explicitName, SqlSelectFrame resolver)
    {
        RequireNoAggregate(term, resolver);
        SqlCollation collation = explicitName is not null
            ? SqlCollations.Find(explicitName)
            : SqlExpressionTraits.ColumnCollationOf(bare, resolver) ?? SqlCollations.Binary;
        SqlExpressionEvaluator evaluator = resolver.Context.Executor.Evaluator;
        return new SqlGroupKey(row => evaluator.Evaluate(term, row), new SqlValueComparer(collation));
    }

    private static void RequireNoAggregate(SqlExpression expression, SqlSelectFrame resolver)
    {
        SqlReferenceCheck check = new(resolver.Context.Executor.Environment.Functions);
        check.Check(expression, resolver, aggregatesAllowed: true);
        if (check.SawAggregate)
        {
            throw new SqlException(AggregateInGroupBy);
        }
    }
}

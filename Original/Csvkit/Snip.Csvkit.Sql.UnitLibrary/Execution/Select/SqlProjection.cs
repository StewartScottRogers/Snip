using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Evaluation;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>A select core's result columns, planned once and then computed for each row or group.</summary>
internal sealed class SqlProjection
{
    private readonly IReadOnlyList<SqlProjectionItem> items;
    private readonly SqlExpressionEvaluator evaluator;

    private SqlProjection(IReadOnlyList<SqlProjectionItem> items, SqlExpressionEvaluator evaluator)
    {
        this.items = items;
        this.evaluator = evaluator;
    }

    /// <summary>The result's columns.</summary>
    internal IReadOnlyList<SqlSelectedColumn> Columns => [.. items.Select(item => item.Output)];

    /// <summary>The result columns with the expression or <c>*</c> column each is computed from, in order.</summary>
    internal IReadOnlyList<SqlProjectionItem> Items => items;

    /// <summary>How many columns the result has.</summary>
    internal int Count => items.Count;

    /// <summary>The aliases of the result columns that have one, in order.</summary>
    internal static IReadOnlyList<SqlAlias> AliasesOf(IEnumerable<SqlResultColumn> columns) =>
        [.. columns.OfType<SqlExpressionResultColumn>().Where(column => column.Alias is not null).Select(column => new SqlAlias(column.Alias!, column.Expression))];

    /// <summary>Plans the result columns, checking their names and expanding each star.</summary>
    /// <param name="columns">The result columns as written.</param>
    /// <param name="resolver">A frame that resolves names against the FROM clause only, reading no value.</param>
    /// <param name="check">The name check, which also notes an aggregate call.</param>
    internal static SqlProjection Plan(IEnumerable<SqlResultColumn> columns, SqlSelectFrame resolver, SqlReferenceCheck check)
    {
        List<SqlProjectionItem> items = [];
        foreach (SqlResultColumn column in columns)
        {
            if (column is SqlExpressionResultColumn expression)
            {
                items.Add(ItemOf(expression, items.Count + 1, resolver, check));
            }
            else
            {
                items.AddRange(SqlStarExpansion.Expand((SqlStarResultColumn)column, resolver.Context.Relation).Select(ItemOf));
            }
        }

        return new SqlProjection(items, resolver.Context.Executor.Evaluator);
    }

    /// <summary>The index of the first result column whose alias is <paramref name="name"/>, or null.</summary>
    internal int? IndexOfAlias(string name)
    {
        int index = items.ToList().FindIndex(item => item.Alias is not null && SqlNames.Match(item.Alias, name));
        return index >= 0 ? index : null;
    }

    /// <summary>The result row of a frame.</summary>
    internal SqlValue[] Evaluate(SqlSelectFrame frame) =>
        [.. items.Select(item => item.Column is not null ? item.Column.ValueIn(frame.Row) : evaluator.Evaluate(item.Expression!, frame))];

    private static SqlProjectionItem ItemOf(SqlExpressionResultColumn column, int position, SqlSelectFrame resolver, SqlReferenceCheck check)
    {
        check.Check(column.Expression, resolver, aggregatesAllowed: true);
        SqlSelectedColumn output = new(
            SqlColumnNames.NameOf(column, resolver.Context.Relation),
            SqlExpressionTraits.AffinityOf(column.Expression, resolver),
            SqlExpressionTraits.ColumnCollationOf(column.Expression, resolver),
            SqlComparisonCollation.ExplicitName(column.Expression))
        {
            SourceName = SqlColumnNames.SourceNameOf(column, position),
            ViewName = SqlColumnNames.ViewNameOf(column, position, resolver.Context.Relation),
        };
        return new SqlProjectionItem(output, column.Expression, null, column.Alias);
    }

    private static SqlProjectionItem ItemOf(SqlBoundColumn column) =>
        new(new SqlSelectedColumn(column.Column.Name, column.Column.Affinity, column.Column.Collation, null), null, column, null);
}

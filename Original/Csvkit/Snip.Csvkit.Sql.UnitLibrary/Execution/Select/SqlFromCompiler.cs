using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Evaluation;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>
/// Reads a FROM clause (<c>lang_select.html</c> section 2.2) into the relation names resolve against and the plan that
/// produces its rows. Tables come from <see cref="ITableSource"/>; a subquery runs once, here. Errors, observed from
/// sqlite3 3.50.4 and raised before any name outside the FROM clause is checked: <c>no such table: name</c> (a
/// table-valued function too, since none is built in), <c>a NATURAL join may not have an ON or USING clause</c> (after
/// its right side is found), <c>cannot join using column c - column not present in both tables</c>.
/// </summary>
/// <param name="executor">The executor, which runs subqueries.</param>
/// <param name="outer">The row of the statement this one is a subquery of, or null.</param>
/// <param name="readsRowIds">Whether a rowid that is no column may be read, so that the rows must carry it.</param>
internal sealed class SqlFromCompiler(SqlSelectExecutor executor, ISqlEvaluationScope? outer, bool readsRowIds)
{
    /// <summary>The relation and the plan of a FROM clause, or of none.</summary>
    internal (SqlRelation Relation, SqlJoinPlan Plan) Compile(SqlTableSource? from) =>
        from is null ? (SqlRelation.Empty, SqlScanPlan.SingleRow) : Compile(from, 0);

    private (SqlRelation Relation, SqlJoinPlan Plan) Compile(SqlTableSource source, int offset) => source switch
    {
        SqlJoinSource join => CompileJoin(join, offset),
        SqlTableReference table => CompileTable(table, offset),
        SqlSubquerySource subquery => CompileSubquery(subquery, offset),
        _ => throw NoSuchTable(((SqlTableFunctionSource)source).Function),
    };

    private (SqlRelation Relation, SqlJoinPlan Plan) CompileJoin(SqlJoinSource join, int offset)
    {
        (SqlRelation leftRelation, SqlJoinPlan leftPlan) = Compile(join.Left, offset);
        int rightStart = offset + leftRelation.Width;
        (SqlRelation rightRelation, SqlJoinPlan rightPlan) = Compile(join.Right, rightStart);
        if (join.IsNatural && (join.On is not null || join.Using.Count > 0))
        {
            throw new SqlException("a NATURAL join may not have an ON or USING clause");
        }

        IEnumerable<string> names = join.IsNatural ? CommonNames(leftRelation, rightRelation) : join.Using;
        SqlUsingPair[] pairs = [.. names.Select(name => PairOf(name, leftRelation, rightRelation)).Distinct()];
        SqlJoinNode plan = new(leftPlan, rightPlan, join.Kind, join.On, pairs, rightStart, rightRelation.Width);
        return (SqlRelation.Join(leftRelation, rightRelation, pairs), plan);
    }

    private (SqlRelation Relation, SqlJoinPlan Plan) CompileSubquery(SqlSubquerySource subquery, int offset)
    {
        SqlSelectResult result = executor.Execute(subquery.Select, outer);
        string[] names = SqlColumnNames.MakeUnique(result.Columns.Select(column => column.SourceName));
        SqlTableColumn[] columns = [.. result.Columns.Select((column, index) =>
            new SqlTableColumn(names[index], column.Affinity, column.FindCollation() ?? SqlCollations.Binary))];
        return Leaf(new SqlSource(subquery.Alias, "*", false, columns, offset), new SqlScanPlan(offset, result.Rows));
    }

    private (SqlRelation Relation, SqlJoinPlan Plan) CompileTable(SqlTableReference table, int offset)
    {
        SqlTableContents contents = executor.Environment.Tables.TryFindTable(table.Table, out SqlTableContents? found)
            ? found
            : throw NoSuchTable(table.Table);
        IEnumerable<long>? rowIds = CarriedRowIdsOf(contents);
        SqlSource source = new(table.Alias ?? table.Table.Name, table.Table.Schema ?? "main", true, contents.Columns, offset)
        {
            RowIdIndex = rowIds is null ? contents.RowIdColumn : contents.Columns.Count,
            VirtualColumns = contents.VirtualColumns,
        };
        return Leaf(source, new SqlScanPlan(offset, contents.Rows, rowIds) { KeyedRows = contents.KeyedRows });
    }

    // An INTEGER PRIMARY KEY is read in its own place.
    private IEnumerable<long>? CarriedRowIdsOf(SqlTableContents contents) => readsRowIds && contents.RowIdColumn is null ? contents.RowIds : null;

    private static (SqlRelation Relation, SqlJoinPlan Plan) Leaf(SqlSource source, SqlScanPlan plan) =>
        (new SqlRelation([source], [.. source.BoundColumns()]), plan);

    // NATURAL joins on every right column whose name a visible left column has; none makes it a cross join (observed).
    private static IEnumerable<string> CommonNames(SqlRelation left, SqlRelation right) =>
        right.Visible.Select(column => column.Column.Name)
            .Where(name => left.Visible.Any(column => SqlNames.Match(column.Column.Name, name)));

    private static SqlUsingPair PairOf(string name, SqlRelation left, SqlRelation right)
    {
        SqlBoundColumn? leftColumn = left.Visible.FirstOrDefault(column => SqlNames.Match(column.Column.Name, name));
        SqlBoundColumn? rightColumn = right.Visible.FirstOrDefault(column => SqlNames.Match(column.Column.Name, name));
        return leftColumn is not null && rightColumn is not null
            ? new SqlUsingPair(leftColumn, rightColumn)
            : throw new SqlException($"cannot join using column {name} - column not present in both tables");
    }

    private SqlException NoSuchTable(SqlQualifiedName name)
    {
        string? schema = name.Schema ?? executor.Environment.UnqualifiedSchema;
        return new SqlException(schema is null ? $"no such table: {name.Name}" : $"no such table: {schema}.{name.Name}");
    }
}

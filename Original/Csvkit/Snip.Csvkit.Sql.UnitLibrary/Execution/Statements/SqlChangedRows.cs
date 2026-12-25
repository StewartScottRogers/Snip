using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// The rows an INSERT, UPDATE or DELETE changed, counted and, with a RETURNING clause (<c>lang_returning.html</c>), turned
/// into result rows. Each is computed as soon as its row is written, so a subquery sees the table as it is by then
/// (observed). RETURNING reads the changed table only, by its own name, not an alias, a schema, <c>excluded</c> or an
/// UPDATE's FROM (observed).
/// </summary>
internal sealed class SqlChangedRows
{
    private readonly SqlStatementContext context;
    private readonly SqlTable table;
    private readonly SqlRelation relation;
    private readonly List<IReadOnlyList<SqlValue>> returned = [];
    private SqlProjection? projection;
    private int count;

    private SqlChangedRows(SqlStatementContext context, SqlTable table)
    {
        this.context = context;
        this.table = table;
        SqlSource source = new(table.Name, table.Schema, false, table.SelectColumns, 0) { VirtualColumns = table.VirtualColumns };
        relation = new SqlRelation([source], [.. source.BoundColumns()]);
    }

    /// <summary>Checks a RETURNING clause's columns before any row is written.</summary>
    /// <param name="context">The statement.</param>
    /// <param name="table">The table it changes.</param>
    /// <param name="returning">The RETURNING columns, or empty.</param>
    /// <exception cref="SqlException">
    /// A name does not resolve, or <c>misuse of aggregate function name()</c>.
    /// </exception>
    internal static SqlChangedRows Plan(SqlStatementContext context, SqlTable table, SqlList<SqlResultColumn> returning)
    {
        SqlChangedRows rows = new(context, table);
        if (returning.Count > 0)
        {
            rows.projection = rows.ProjectionOf(returning);
        }

        return rows;
    }

    /// <summary>
    /// Counts a changed row and computes its RETURNING columns; does nothing for null, a row that was skipped. A view's row is not
    /// counted (observed).
    /// </summary>
    internal void Add(SqlTableRow? row)
    {
        if (row is null)
        {
            return;
        }

        count += table.IsViewRows ? 0 : 1;
        if (projection is not null)
        {
            returned.Add(projection.Evaluate(FrameOf(row.RowId, [.. row.Values], false)));
        }
    }

    /// <summary>Leaves the RETURNING rows as the statement's result.</summary>
    /// <returns>How many rows changed.</returns>
    internal int Finish()
    {
        context.Outcome.Returned = projection is null ? null : new SqlSelectResult(projection.Columns, returned);
        return count;
    }

    // Observed: an unknown name is found before an aggregate. The parser refuses "t.*".
    private SqlProjection ProjectionOf(SqlList<SqlResultColumn> returning)
    {
        SqlReferenceCheck names = new(context.Select.Environment.Functions);
        SqlSelectFrame resolver = FrameOf(0, relation.NullRow(), true);
        SqlProjection planned = SqlProjection.Plan(returning.Select(NamedAsDeclared), resolver, names);
        foreach (SqlExpressionResultColumn column in returning.OfType<SqlExpressionResultColumn>())
        {
            names.Check(column.Expression, resolver, aggregatesAllowed: false);
        }

        return planned;
    }

    // The rowid, which the relation has no column for, resolves in the outer scope.
    private SqlSelectFrame FrameOf(long rowId, SqlValue[] row, bool resolvesOnly)
    {
        SqlTableRowScope rowIdScope = new(context, table, null, rowId, row) { AnswersToSchema = false };
        return new SqlSelectFrame(new SqlFrameContext(context.Select, relation, rowIdScope) { ResolvesOnly = resolvesOnly }, row);
    }

    // Observed: rowid, oid and _rowid_ are named by the INTEGER PRIMARY KEY column, else "rowid".
    private SqlResultColumn NamedAsDeclared(SqlResultColumn column) =>
        column is SqlExpressionResultColumn { Alias: null, Expression: SqlColumnExpression name } bare && table.IsRowIdName(name.Name)
            ? bare with { Alias = table.Key.AliasColumn is int alias ? table.Columns[alias].Name : "rowid" }
            : column;
}

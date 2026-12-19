using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// The terms of a UNIQUE or PRIMARY KEY constraint or of an index, checked as SQLite checks them while it builds the
/// schema, and the unique keys made from them (<c>lang_createtable.html</c> 3.6, <c>lang_createindex.html</c>,
/// <c>expridx.html</c>, <c>partialindex.html</c>).
/// </summary>
internal static class SqlIndexParts
{
    /// <summary>
    /// A constraint's terms: each a column, with an optional COLLATE, else
    /// <c>expressions prohibited in PRIMARY KEY and UNIQUE constraints</c> or <c>no such column: name</c> (observed).
    /// </summary>
    internal static SqlIndexPart[] OfConstraint(SqlTable table, SqlList<SqlIndexedColumn> columns) =>
        [.. columns.Select(column => ConstraintPart(table, column.Expression))];

    /// <summary>
    /// An index's terms: a column, or an expression of the table's columns (not its rowid) with no subquery and no
    /// non-deterministic function (observed: <c>subqueries prohibited in index expressions</c>).
    /// </summary>
    internal static SqlIndexPart[] OfIndex(SqlStatementContext context, SqlTable table, SqlList<SqlIndexedColumn> columns) =>
        [.. columns.Select(column => IndexPart(context, table, column.Expression))];

    /// <summary>What <c>UNIQUE constraint failed</c> names the keys by: <c>t.a, t.b</c>, or <c>index 'name'</c> with an expression.</summary>
    internal static string LabelOf(SqlTable table, IReadOnlyList<SqlIndexPart> parts, string? indexName) =>
        parts.All(part => part.ColumnIndex is not null)
            ? string.Join(", ", parts.Select(part => $"{table.Name}.{table.Columns[part.ColumnIndex!.Value].Name}"))
            : $"index '{indexName}'";

    /// <summary>The unique keys of a table's rows under these terms, kept only for rows a partial index's WHERE is true for.</summary>
    internal static SqlUniqueIndex Unique(
        SqlStatementContext context,
        SqlTable table,
        IReadOnlyList<SqlIndexPart> parts,
        string label,
        SqlConflictResolution? onConflict,
        SqlExpression? where) =>
        new(label, [.. parts.Select(part => part.Collation)], onConflict, (rowId, row) => KeyOf(context, table, parts, where, rowId, row));

    private static SqlValue[]? KeyOf(
        SqlStatementContext context,
        SqlTable table,
        IReadOnlyList<SqlIndexPart> parts,
        SqlExpression? where,
        long rowId,
        IReadOnlyList<SqlValue> row)
    {
        SqlTableRowScope scope = new(context, table, null, rowId, row);
        if (where is not null && context.Evaluator.IsTrue(where, scope) != true)
        {
            return null;
        }

        SqlValue[] key = [.. parts.Select(part => part.ColumnIndex is int column ? row[column] : context.Evaluator.Evaluate(part.Expression, scope))];
        return Array.Exists(key, value => value.IsNull) ? null : key;
    }

    private static SqlIndexPart ConstraintPart(SqlTable table, SqlExpression term)
    {
        (SqlExpression expression, string? collation) = SqlExpressionRules.WithoutCollate(term);
        if (expression is not SqlColumnExpression { Schema: null, Table: null } name)
        {
            throw new SqlException("expressions prohibited in PRIMARY KEY and UNIQUE constraints");
        }

        int column = table.FindColumn(name.Name);
        return column >= 0
            ? new SqlIndexPart(expression, CollationOf(collation, table.Columns[column].Collation), column)
            : throw new SqlException($"no such column: {name.Name}");
    }

    private static SqlIndexPart IndexPart(SqlStatementContext context, SqlTable table, SqlExpression term)
    {
        (SqlExpression expression, string? collation) = SqlExpressionRules.WithoutCollate(term);
        if (SqlExpressionRules.HasSubquery(expression))
        {
            throw new SqlException("subqueries prohibited in index expressions");
        }

        SqlExpressionRules.RequireDeterministic(expression);
        new SqlReferenceCheck(context.Select.Environment.Functions)
            .Check(expression, new SqlTableRowScope(context, table, null, 0, null) { ReadsRowId = false }, false);
        int column = expression is SqlColumnExpression name ? table.FindColumn(name.Name) : -1;
        return column >= 0
            ? new SqlIndexPart(expression, CollationOf(collation, table.Columns[column].Collation), column)
            : new SqlIndexPart(expression, CollationOf(collation, SqlCollations.Binary), null);
    }

    private static SqlCollation CollationOf(string? written, SqlCollation otherwise) =>
        written is null ? otherwise : SqlCollations.Find(written);
}

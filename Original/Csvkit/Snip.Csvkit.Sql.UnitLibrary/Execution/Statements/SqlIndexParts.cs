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
        [.. columns.Select(column => ConstraintPart(table, column))];

    /// <summary>
    /// An index's terms: a column, or an expression of the table's columns (not its rowid) with no subquery and no
    /// non-deterministic function (observed: <c>subqueries prohibited in index expressions</c>).
    /// </summary>
    internal static SqlIndexPart[] OfIndex(SqlStatementContext context, SqlTable table, SqlList<SqlIndexedColumn> columns) =>
        [.. columns.Select(column => IndexPart(context, table, column))];

    /// <summary>What <c>UNIQUE constraint failed</c> names the keys by: <c>t.a, t.b</c>, or <c>index 'name'</c> with an expression.</summary>
    internal static string LabelOf(SqlTable table, IReadOnlyList<SqlIndexPart> parts, string? indexName) =>
        parts.All(part => part.ColumnIndex is not null)
            ? string.Join(", ", parts.Select(part => $"{table.Name}.{table.Columns[part.ColumnIndex!.Value].Name}"))
            : $"index '{indexName}'";

    /// <summary>What holds rows to a UNIQUE index's keys; a key with a NULL term conflicts with nothing, so it is not kept.</summary>
    internal static SqlUniqueIndex Unique(SqlIndexKeys keys, string label, SqlConflictResolution? onConflict) =>
        new(label, [.. keys.Parts.Select(part => part.Collation)], onConflict, (rowId, row) => keys.KeyOf(rowId, row) is SqlValue[] key && !Array.Exists(key, value => value.IsNull) ? key : null, () => keys.ColumnsRead) { Terms = keys.RowKeyTerms };

    private static SqlIndexPart ConstraintPart(SqlTable table, SqlIndexedColumn term)
    {
        (SqlExpression expression, string? collation) = SqlExpressionRules.WithoutCollate(term.Expression);
        if (expression is not SqlColumnExpression { Schema: null, Table: null } name)
        {
            throw new SqlException("expressions prohibited in PRIMARY KEY and UNIQUE constraints");
        }

        int column = table.FindColumn(name.Name);
        return column >= 0
            ? new SqlIndexPart(expression, CollationOf(collation, table.Columns[column].Collation), column, term.Direction)
            : throw new SqlException($"no such column: {name.Name}");
    }

    private static SqlIndexPart IndexPart(SqlStatementContext context, SqlTable table, SqlIndexedColumn term)
    {
        (SqlExpression expression, string? collation) = SqlExpressionRules.WithoutCollate(term.Expression);
        if (SqlExpressionRules.HasSubquery(expression))
        {
            throw new SqlException("subqueries prohibited in index expressions");
        }

        SqlExpressionRules.RequireDeterministic(expression, "index expressions");
        new SqlReferenceCheck(context.Select.Environment.Functions)
            .Check(expression, new SqlTableRowScope(context, table, null, 0, null) { ReadsRowId = false }, false);
        int column = expression is SqlColumnExpression name ? table.FindColumn(name.Name) : -1;
        return column >= 0
            ? new SqlIndexPart(expression, CollationOf(collation, table.Columns[column].Collation), column, term.Direction)
            : new SqlIndexPart(expression, CollationOf(collation, SqlCollations.Binary), null, term.Direction);
    }

    private static SqlCollation CollationOf(string? written, SqlCollation otherwise) =>
        written is null ? otherwise : SqlCollations.Find(written);
}

using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// <c>INSERT [OR conflict]</c> and <c>REPLACE</c> (<c>lang_insert.html</c>): every row of VALUES or SELECT, read whole
/// before the first is written, or one row of DEFAULT VALUES. A column the list leaves out takes its DEFAULT; a row
/// without a rowid takes the next one. Messages are observed.
/// </summary>
internal static class SqlInsertRun
{
    /// <summary>Inserts the rows; returns how many were written.</summary>
    internal static int Run(SqlStatementContext context, SqlInsertStatement insert)
    {
        SqlTable table = context.Catalogue.RequireTable(insert.Table);
        SqlStatementRefusals.Refuse(insert.Upserts.Count > 0, "upsert (ON CONFLICT DO) is not supported yet");
        SqlStatementRefusals.Refuse(insert.Returning.Count > 0, "RETURNING is not supported yet");
        int[] targets = insert.Columns.Count > 0
            ? SqlColumnTargets.Of(table, insert.Columns, name => $"table {table.Name} has no column named {name}")
            : [.. Enumerable.Range(0, table.Columns.Count)];
        IReadOnlyList<IReadOnlyList<SqlValue>> rows = ReadSource(context, insert, table, ref targets);
        SqlRowWriter writer = new(context, table, insert.OrConflict);
        int written = 0;
        foreach (IReadOnlyList<SqlValue> source in rows)
        {
            written += InsertRow(context, table, writer, targets, source) ? 1 : 0;
        }

        return written;
    }

    private static IReadOnlyList<IReadOnlyList<SqlValue>> ReadSource(SqlStatementContext context, SqlInsertStatement insert, SqlTable table, ref int[] targets)
    {
        if (insert.Source is not SqlSelectStatement source)
        {
            targets = [];
            return [[]];
        }

        SqlSelectResult result = context.Select.Execute(source with { With = [.. insert.With, .. source.With] });
        int supplied = result.Columns.Count;
        if (supplied != targets.Length)
        {
            throw new SqlException(insert.Columns.Count > 0
                ? $"{supplied} values for {targets.Length} columns"
                : $"table {table.Name} has {targets.Length} columns but {supplied} values were supplied");
        }

        return result.Rows;
    }

    private static bool InsertRow(SqlStatementContext context, SqlTable table, SqlRowWriter writer, int[] targets, IReadOnlyList<SqlValue> source)
    {
        SqlValue[] row = [.. Enumerable.Range(0, table.Columns.Count).Select(column => ValueAt(source, Array.IndexOf(targets, column)) ?? SqlDefaultValues.Of(context, table, column))];
        long rowId = RowIdOf(context, table, row, ValueAt(source, Array.IndexOf(targets, SqlColumnTargets.RowId)));
        SqlStoredRows.Store(table, rowId, row);
        if (!writer.Write(null, rowId, row))
        {
            return false;
        }

        SqlSequence.Note(context.Catalogue, table, rowId);
        return true;
    }

    // The INTEGER PRIMARY KEY's value, else the rowid named in the column list; NULL or none takes the next rowid.
    private static long RowIdOf(SqlStatementContext context, SqlTable table, SqlValue[] row, SqlValue? listed)
    {
        SqlValue given = (table.Key.AliasColumn is int alias ? row[alias] : listed) ?? SqlValue.Null;
        return given.IsNull ? SqlRowIds.Next(context.Catalogue, table) : SqlRowIds.FromValue(given);
    }

    // The source value for a target, or null when the target is not listed.
    private static SqlValue? ValueAt(IReadOnlyList<SqlValue> source, int position) =>
        position >= 0 ? source[position] : null;
}

using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// <c>INSERT [OR conflict]</c> and <c>REPLACE</c> (<c>lang_insert.html</c>): every row of VALUES or SELECT, read whole
/// before the first is written, or one row of DEFAULT VALUES. A column the list leaves out takes its DEFAULT; a row
/// without a rowid takes the next one. ON CONFLICT clauses act on rows that are not unique (<c>lang_upsert.html</c>). Messages are observed.
/// </summary>
internal static class SqlInsertRun
{
    /// <summary>Inserts the rows; returns how many were written.</summary>
    internal static int Run(SqlStatementContext context, SqlInsertStatement insert)
    {
        SqlAssignmentPlan.RequireMatchingCounts(insert.Upserts.SelectMany(upsert => upsert.Updates ?? []));
        SqlTable table = context.RequireTable(insert.Table);
        int[] targets = insert.Columns.Count > 0
            ? SqlColumnTargets.Of(table, insert.Columns, "INSERT into", name => $"table {table.Name} has no column named {name}")
            : SqlColumnTargets.WithoutList(table);
        IReadOnlyList<IReadOnlyList<SqlValue>> rows = ReadSource(context, insert, table, ref targets);
        context = context.With(insert.With);
        bool givesRowId = targets.Contains(table.Key.AliasColumn ?? SqlColumnTargets.RowId);
        SqlUpsertPlan? upserts = insert.Upserts.Count > 0 ? new SqlUpsertPlan(context, table, insert, givesRowId) : null;
        SqlChangedRows changed = SqlChangedRows.Plan(context, table, insert.Returning);
        SqlRowWriter writer = new(context, table, insert.OrConflict, upserts);
        if (rows.Count > 0)
        {
            table.RequireNoTrigger();
        }

        foreach (IReadOnlyList<SqlValue> source in rows)
        {
            changed.Add(InsertRow(context, table, writer, targets, source));
        }

        return changed.Finish();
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

    private static SqlTableRow? InsertRow(SqlStatementContext context, SqlTable table, SqlRowWriter writer, int[] targets, IReadOnlyList<SqlValue> source)
    {
        SqlValue[] row = [.. Enumerable.Range(0, table.Columns.Count).Select(column => ValueAt(source, Array.IndexOf(targets, column)) ?? SqlDefaultValues.Of(context, table, column))];
        long rowId = RowIdOf(context, table, row, ValueAt(source, Array.IndexOf(targets, SqlColumnTargets.RowId)));
        SqlStoredRows.Store(table, rowId, row);
        SqlTableRow? written = writer.Write(null, rowId, row);

        // Observed: a row that is skipped or turned into an update uses up its rowid all the same.
        SqlSequence.Note(context.Catalogue, table, rowId);
        return written;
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

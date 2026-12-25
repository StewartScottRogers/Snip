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
        SqlConflictResolution? conflict = context.ConflictFor(insert.OrConflict);
        SqlWriteTarget target = SqlWriteTarget.Of(context, insert.Table, SqlTriggerEvent.Insert, [], conflict);
        SqlTable table = target.Table;
        int[] targets = insert.Columns.Count > 0
            ? SqlColumnTargets.Of(table, insert.Columns, "INSERT into", name => $"table {table.Name} has no column named {name}")
            : SqlColumnTargets.WithoutList(table);
        IReadOnlyList<IReadOnlyList<SqlValue>> rows = ReadSource(context, insert, table, ref targets);
        RequireNoUpsertOfView(insert, table);
        bool givesRowId = targets.Contains(table.Key.AliasColumn ?? SqlColumnTargets.RowId);
        SqlUpsertPlan? upserts = insert.Upserts.Count > 0 ? new SqlUpsertPlan(context.KeepingSubqueries().With(insert.With), table, insert, givesRowId) : null;
        context = context.With(insert.With);
        SqlChangedRows changed = SqlChangedRows.Plan(context, table, insert.Returning);
        SqlRowInserter inserter = new(context, target, new SqlRowWriter(context, table, conflict, upserts), targets, changed);
        target.Triggers.RequireRunnableFor(rows.Count);
        foreach (IReadOnlyList<SqlValue> source in rows)
        {
            inserter.Insert(source);
        }

        return changed.Finish();
    }

    private static void RequireNoUpsertOfView(SqlInsertStatement insert, SqlTable table)
    {
        if (table.IsViewRows && insert.Upserts.Count > 0)
        {
            throw new SqlException("cannot UPSERT a view");
        }
    }

    private static IReadOnlyList<IReadOnlyList<SqlValue>> ReadSource(SqlStatementContext context, SqlInsertStatement insert, SqlTable table, ref int[] targets)
    {
        if (insert.Source is not SqlSelectStatement source)
        {
            targets = [];
            return [[]];
        }

        SqlSelectStatement select = source with { With = [.. insert.With, .. source.With] };
        SqlSelectResult result = SqlDeepStack.Run(() => context.Select.Execute(select, context.TriggerRow));
        int supplied = result.Columns.Count;
        if (supplied != targets.Length)
        {
            throw new SqlException(insert.Columns.Count > 0
                ? $"{supplied} values for {targets.Length} columns"
                : $"table {table.Name} has {targets.Length} columns but {supplied} values were supplied");
        }

        return result.Rows;
    }
}

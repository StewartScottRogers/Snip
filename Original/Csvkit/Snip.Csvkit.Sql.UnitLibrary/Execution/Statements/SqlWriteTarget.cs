using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Execution.Select;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>What an INSERT, UPDATE or DELETE writes to, and the triggers its writes fire.</summary>
/// <param name="Table">The table; for a view with an INSTEAD OF trigger, its rows as a table of no schema (<see cref="SqlTable.IsViewRows"/>).</param>
/// <param name="Triggers">The triggers.</param>
internal sealed record SqlWriteTarget(SqlTable Table, SqlRowTriggers Triggers)
{
    /// <summary>Finds the table or view a statement names.</summary>
    /// <param name="context">The statement, before its WITH clause, whose tables are never what is written to.</param>
    /// <param name="name">The name.</param>
    /// <param name="triggerEvent">What the statement does.</param>
    /// <param name="columnsSet">The names an UPDATE sets, as written; empty for another statement.</param>
    /// <param name="conflict">What the statement does about a conflict, or null when it does not say.</param>
    /// <exception cref="SqlException">
    /// Nothing has the name, or it is a view without a trigger for the write: <c>cannot modify v because it is a view</c>.
    /// </exception>
    internal static SqlWriteTarget Of(SqlStatementContext context, SqlQualifiedName name, SqlTriggerEvent triggerEvent, IReadOnlyCollection<string> columnsSet, SqlConflictResolution? conflict)
    {
        if (context.FindTableOrView(name) is SqlView view)
        {
            SqlRowTriggers insteadOf = new(context, view, triggerEvent, columnsSet, conflict);
            if (!insteadOf.IsEmpty)
            {
                return new SqlWriteTarget(RowsOf(context, view, triggerEvent), insteadOf);
            }
        }

        SqlTable table = context.RequireTable(name);
        return new SqlWriteTarget(table, new SqlRowTriggers(context, table, triggerEvent, columnsSet, conflict));
    }

    // An INSERT reads no row of the view.
    private static SqlTable RowsOf(SqlStatementContext context, SqlView view, SqlTriggerEvent triggerEvent)
    {
        SqlTableContents contents = triggerEvent == SqlTriggerEvent.Insert
            ? SqlTablesAndViews.CompiledColumnsOf(context.Catalogue, context.Select.Environment, view)
            : context.ContentsOf(view);
        SqlColumnSchema[] columns = [.. contents.Columns.Select(column => new SqlColumnSchema(column.Name, string.Empty, column.Affinity, column.Collation, null, false, null))];
        SqlTable rows = new(view.Schema, view.Name, columns, SqlTableKey.RowIdOnly, [], string.Empty) { IsViewRows = true };
        for (int index = 0; index < contents.Rows.Count; index++)
        {
            rows.Put(index + 1, [.. contents.Rows[index]]);
        }

        return rows;
    }
}

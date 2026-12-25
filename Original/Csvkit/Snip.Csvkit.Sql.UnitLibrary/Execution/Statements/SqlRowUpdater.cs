using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// Writes the rows an UPDATE or an upsert's DO UPDATE changes, and runs their triggers. Observed: <c>NEW</c> has the columns'
/// affinities applied before the BEFORE triggers run, a wrong STRICT type is an error before them, and every other constraint is
/// checked after them; a row that they move or delete is not written; the columns SET does not name are read again after them.
/// </summary>
/// <param name="context">The statement.</param>
/// <param name="target">What it writes to.</param>
/// <param name="conflict">What it does about a conflict, or null when it does not say.</param>
internal sealed class SqlRowUpdater(SqlStatementContext context, SqlWriteTarget target, SqlConflictResolution? conflict)
{
    private readonly SqlTable table = target.Table;
    private readonly SqlRowWriter writer = new(context, target.Table, conflict, null);

    /// <summary>Writes a changed row.</summary>
    /// <param name="change">The change of a row that is in the table.</param>
    /// <param name="changed">What notes the row as written, before its AFTER triggers run; null for an upsert, whose INSERT does.</param>
    /// <returns>The row as written, or null when it was not.</returns>
    /// <exception cref="SqlException">A constraint, an expression or a trigger fails.</exception>
    internal SqlTableRow? Update(SqlRowChange change, SqlChangedRows? changed)
    {
        SqlValue[] found = table.FindRow(change.RowId)!;
        SqlTableRow old = new(change.RowId, found);
        SqlRowChange? allowed = target.Triggers.HasBefore ? AfterBeforeTriggers(change, found, old, changed) : change;
        SqlTableRow? written = allowed is null ? null : writer.Write(allowed);
        changed?.Add(written);
        if (written is not null)
        {
            target.Triggers.RunAfter(table, old, written);
        }

        return written;
    }

    // What is left to write of the change, or null: a view's row never is.
    private SqlRowChange? AfterBeforeTriggers(SqlRowChange change, SqlValue[] found, SqlTableRow old, SqlChangedRows? changed)
    {
        SqlTableRow shown = AsShown(change);
        if (!target.Triggers.RunBefore(table, old, shown))
        {
            return null;
        }

        if (table.IsViewRows)
        {
            changed!.Add(shown);
            return null;
        }

        return table.FindRowAt(change.RowId, found) is long rowId ? change.Over(rowId, table.FindRow(rowId)!) : null;
    }

    private SqlTableRow AsShown(SqlRowChange change)
    {
        long rowId = change.NewRowId is null ? change.RowId : SqlRowIds.FromValue(change.NewRowId);
        SqlValue[] row = [.. change.Row];
        SqlStoredRows.Store(table, rowId, row);
        SqlStrictType.RequireStorable(table, row);
        return new SqlTableRow(rowId, row);
    }
}

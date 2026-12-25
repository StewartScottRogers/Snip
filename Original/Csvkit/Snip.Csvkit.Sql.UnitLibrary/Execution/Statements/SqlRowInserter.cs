using Snip.Csvkit.Sql.Evaluation;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// Writes the rows of an INSERT and runs their triggers. Observed: in a BEFORE trigger the columns' affinities are applied to
/// <c>NEW</c> and a rowid that is not given is -1, as it is chosen after them; a rowid that is no integer and a wrong STRICT type are
/// errors before them, and every other constraint is checked after them.
/// </summary>
/// <param name="context">The statement.</param>
/// <param name="target">What it writes to.</param>
/// <param name="writer">Checks and writes each row.</param>
/// <param name="targets">The columns the source gives values for (<see cref="SqlColumnTargets"/>).</param>
/// <param name="changed">Notes each row written.</param>
internal sealed class SqlRowInserter(SqlStatementContext context, SqlWriteTarget target, SqlRowWriter writer, int[] targets, SqlChangedRows changed)
{
    private readonly SqlTable table = target.Table;

    /// <summary>Inserts a row.</summary>
    /// <param name="source">Its values, one per target.</param>
    /// <exception cref="SqlException">A constraint, an expression or a trigger fails.</exception>
    internal void Insert(IReadOnlyList<SqlValue> source)
    {
        SqlValue[] row = [.. Enumerable.Range(0, table.Columns.Count).Select(column => ValueAt(source, column) ?? SqlDefaultValues.Of(context, table, column))];
        if (table.IsViewRows)
        {
            InsertIntoView(row);
            return;
        }

        // The INTEGER PRIMARY KEY's value, else the rowid named in the column list.
        SqlValue given = (table.Key.AliasColumn is int alias ? row[alias] : ValueAt(source, SqlColumnTargets.RowId)) ?? SqlValue.Null;
        if (!target.Triggers.HasBefore || target.Triggers.RunBefore(table, null, AsShown(row, given)))
        {
            Write(row, given);
        }
    }

    private void Write(SqlValue[] row, SqlValue given)
    {
        long rowId = given.IsNull ? SqlRowIds.Next(context.Catalogue, table) : SqlRowIds.FromValue(given);
        SqlStoredRows.Store(table, rowId, row);
        SqlTableRow? written = writer.Write(rowId, row);

        // Observed: a row that is skipped or turned into an update uses up its rowid all the same.
        SqlSequence.Note(context.Catalogue, table, rowId);
        changed.Add(written);

        // Another row than this one is what an upsert updated, whose AFTER INSERT triggers do not run (observed).
        if (written is not null && ReferenceEquals(written.Values, row))
        {
            target.Triggers.RunAfter(table, null, written);
        }
    }

    // Observed: a view's columns convert nothing here but an integer in a REAL one.
    private void InsertIntoView(SqlValue[] row)
    {
        for (int column = 0; column < row.Length; column++)
        {
            if (table.Columns[column].Affinity == SqlAffinity.Real && row[column].StorageClass == SqlStorageClass.Integer)
            {
                row[column] = SqlAffinityConversion.Apply(row[column], SqlAffinity.Real);
            }
        }

        SqlTableRow written = new(SqlRowIds.NotChosen, row);
        if (target.Triggers.RunBefore(table, null, written))
        {
            changed.Add(written);
        }
    }

    private SqlTableRow AsShown(SqlValue[] row, SqlValue given)
    {
        long rowId = given.IsNull ? SqlRowIds.NotChosen : SqlRowIds.FromValue(given);
        SqlValue[] shown = [.. row];
        SqlStoredRows.Store(table, rowId, shown);
        SqlStrictType.RequireStorable(table, shown);
        return new SqlTableRow(rowId, shown);
    }

    // The source's value for a target, or null when it is not listed.
    private SqlValue? ValueAt(IReadOnlyList<SqlValue> source, int column)
    {
        int position = Array.IndexOf(targets, column);
        return position >= 0 ? source[position] : null;
    }
}

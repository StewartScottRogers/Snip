using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// Writes one new or changed row after checking its constraints in SQLite's order: NOT NULL in column order, CHECK, the
/// rowid, then the UNIQUE constraints and indexes (<c>lang_conflict.html</c>; observed). Each failure is resolved by the
/// statement's <c>OR</c>, else the constraint's ON CONFLICT, else ABORT: IGNORE skips the row; REPLACE deletes the rows in
/// the way, gives NOT NULL its DEFAULT, and is ABORT for CHECK; FAIL keeps the statement's earlier changes; ROLLBACK also
/// undoes the open transaction. An upsert's clause, where one covers what is not unique, acts instead. A value of another
/// type than its STRICT column's is an error under every one of them, which undoes the statement (ADR-0351). An UPDATE is held
/// only to the constraints of what it sets, as a row of a database file may break the others already (observed; ADR-0172).
/// </summary>
internal sealed class SqlRowWriter
{
    private readonly SqlStatementContext context;
    private readonly SqlTable table;
    private readonly SqlConflictResolution? statementConflict;
    private readonly SqlUpsertPlan? upserts;

    // Observed: a STRICT table's types are checked just before its first CHECK, else before the first UNIQUE index, so a
    // rowid that is taken and is checked first is reported, or resolved, before them.
    private readonly bool checksTypesFirst;
    private readonly SqlUniqueConstraint[] uniqueBeforeTypes;
    private readonly SqlUniqueConstraint[] uniqueAfterTypes;

    /// <summary>Plans the order in which each row is checked.</summary>
    /// <param name="context">The statement.</param>
    /// <param name="table">The table written to.</param>
    /// <param name="statementConflict">The statement's <c>OR</c>, or null.</param>
    /// <param name="upserts">An INSERT's ON CONFLICT clauses, or null.</param>
    /// <exception cref="SqlException">Generated columns read one another in a circle.</exception>
    internal SqlRowWriter(SqlStatementContext context, SqlTable table, SqlConflictResolution? statementConflict, SqlUpsertPlan? upserts)
    {
        this.context = context;
        this.table = table;
        this.statementConflict = statementConflict;
        this.upserts = upserts;
        table.Generated?.RequireWritable();
        checksTypesFirst = table.Checks.Count > 0;
        IReadOnlyList<SqlUniqueConstraint> checkOrder = upserts?.CheckOrder ?? SqlUniqueConstraint.InCheckOrder(table);
        uniqueBeforeTypes = [.. checkOrder.TakeWhile(constraint => !checksTypesFirst && constraint == SqlUniqueConstraint.RowId)];
        uniqueAfterTypes = [.. checkOrder.Skip(uniqueBeforeTypes.Length)];
    }

    /// <summary>Applies the columns' affinities to a changed row, then checks and writes it.</summary>
    /// <returns>The row as written, or null when IGNORE skipped it.</returns>
    /// <exception cref="SqlException">A constraint or a generated column's expression fails, or <c>datatype mismatch</c> for a rowid set to NULL or no integer (observed).</exception>
    internal SqlTableRow? Write(SqlRowChange change)
    {
        long rowId = change.NewRowId is null ? change.RowId : SqlRowIds.FromValue(change.NewRowId);
        SqlStoredRows.Store(table, rowId, change.Row);
        return Write(change, rowId, change.Row);
    }

    /// <summary>Checks and writes a new row.</summary>
    /// <param name="rowId">The row's rowid.</param>
    /// <param name="row">The row's values, stored with each column's affinity.</param>
    /// <returns>The row as written, or as an upsert updated the one in its way; null when it was skipped.</returns>
    internal SqlTableRow? Write(long rowId, SqlValue[] row) => Write(null, rowId, row);

    // The change is an UPDATE's, or null for an INSERT.
    private SqlTableRow? Write(SqlRowChange? change, long rowId, SqlValue[] row)
    {
        if (!PassesNotNull(change, row) || !PassesTypesAndChecks(change, rowId, row))
        {
            return null;
        }

        if (!IsUnique(uniqueBeforeTypes, change, rowId, row, out SqlTableRow? updated))
        {
            return updated;
        }

        if (!checksTypesFirst)
        {
            SqlStrictType.RequireStorable(table, row);
        }

        return IsUnique(uniqueAfterTypes, change, rowId, row, out updated) ? Put(change, rowId, row) : updated;
    }

    // Whether nothing in the way of the row is left; if not, the row an upsert updated instead, or null.
    private bool IsUnique(SqlUniqueConstraint[] constraints, SqlRowChange? change, long rowId, SqlValue[] row, out SqlTableRow? updated)
    {
        foreach (SqlUniqueConstraint constraint in constraints)
        {
            if (constraint.FindConflict(table, change, rowId, row) is long conflict && !Clears(constraint, conflict, rowId, row, out updated))
            {
                return false;
            }
        }

        updated = null;
        return true;
    }

    // Whether the row can still be written: not when an upsert's clause took the conflict or IGNORE skips the row.
    private bool Clears(SqlUniqueConstraint constraint, long conflict, long rowId, SqlValue[] row, out SqlTableRow? updated)
    {
        SqlUpsertAction? action = upserts?.ActionFor(constraint);
        updated = action?.Take(conflict, rowId, row);
        return action is null && ResolveUnique(constraint, conflict);
    }

    private SqlTableRow Put(SqlRowChange? change, long rowId, SqlValue[] row)
    {
        if (change is not null && change.RowId != rowId)
        {
            context.Catalogue.RemoveRow(table, change.RowId);
        }

        context.Catalogue.PutRow(table, rowId, row);
        return new SqlTableRow(rowId, row);
    }

    // Observed: a generated column is checked after every ordinary one, whose NULL a DEFAULT may replace.
    private bool PassesNotNull(SqlRowChange? change, SqlValue[] row) => PassesNotNull(change, row, generated: false) && PassesNotNull(change, row, generated: true);

    private bool PassesNotNull(SqlRowChange? change, SqlValue[] row, bool generated)
    {
        for (int index = 0; index < row.Length; index++)
        {
            SqlColumnSchema column = table.Columns[index];
            if (column.IsGenerated == generated && row[index].IsNull && IsHeldToNotNull(change, index) && !ResolveNotNull(column, row, index))
            {
                return false;
            }
        }

        return true;
    }

    // Observed: a generated column is checked whatever an UPDATE sets, an ordinary one only when it is set itself.
    private bool IsHeldToNotNull(SqlRowChange? change, int column) =>
        table.Columns[column].IsNotNull && (change is null || table.Columns[column].IsGenerated || change.ColumnsSet.Contains(column));

    private bool ResolveNotNull(SqlColumnSchema column, SqlValue[] row, int index)
    {
        SqlConflictResolution resolution = statementConflict ?? column.NotNullConflict ?? SqlConflictResolution.Abort;
        if (resolution == SqlConflictResolution.Replace)
        {
            row[index] = SqlDefaultValues.Of(context, table, index);
            if (!row[index].IsNull)
            {
                table.Generated?.ComputeAll(row);
                return true;
            }

            resolution = SqlConflictResolution.Abort;
        }

        return Resolve(resolution, $"NOT NULL constraint failed: {table.Name}.{column.Name}");
    }

    private bool PassesTypesAndChecks(SqlRowChange? change, long rowId, SqlValue[] row)
    {
        if (checksTypesFirst)
        {
            SqlStrictType.RequireStorable(table, row);
        }

        SqlTableRowScope scope = new(context, table, null, rowId, row);
        foreach (SqlCheckRule check in table.Checks.Where(check => change is null || change.ColumnsSet.Overlaps(check.ColumnsReadIn(table))))
        {
            if (context.Evaluator.IsTrue(check.Condition, scope) == false)
            {
                SqlConflictResolution resolution = statementConflict ?? SqlConflictResolution.Abort;
                return Resolve(resolution == SqlConflictResolution.Replace ? SqlConflictResolution.Abort : resolution, $"CHECK constraint failed: {check.Label}");
            }
        }

        return true;
    }

    private bool ResolveUnique(SqlUniqueConstraint constraint, long conflictingRowId)
    {
        SqlConflictResolution resolution = statementConflict ?? constraint.OnConflictIn(table) ?? SqlConflictResolution.Abort;
        if (resolution == SqlConflictResolution.Replace)
        {
            context.Catalogue.RemoveRow(table, conflictingRowId);
            return true;
        }

        return Resolve(resolution, $"UNIQUE constraint failed: {constraint.LabelIn(table)}");
    }

    // IGNORE skips the row; anything else is the constraint's error, after FAIL marks the changes kept or ROLLBACK
    // undoes the open transaction (ABORT's undo is the executor's, as for every other error).
    private bool Resolve(SqlConflictResolution resolution, string message)
    {
        if (resolution == SqlConflictResolution.Ignore)
        {
            return false;
        }

        context.Outcome.KeepsChangesOnError = resolution == SqlConflictResolution.Fail;
        if (resolution == SqlConflictResolution.Rollback && context.Catalogue.Transaction.IsActive)
        {
            context.Catalogue.Transaction.RollbackOpenTransaction();
        }

        throw new SqlException(message, PythonSqliteErrorClass.IntegrityError);
    }
}

using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Execution.Statements;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Session;

/// <summary>
/// Puts rows a database file already holds in a table without checking NOT NULL, CHECK, UNIQUE or PRIMARY KEY, which SQLite
/// checks only when a row is written. No CHECK is evaluated. Each UNIQUE index still notes every row's key, so later
/// statements are held to it. A STRICT table's types are checked, on the values as the file has them: applying an affinity to
/// a value of another type would change the user's data unseen (ADR-0351).
/// </summary>
/// <param name="context">Evaluates constant defaults, and records what undoes each row.</param>
/// <param name="table">The table the rows are for.</param>
internal sealed class SqlStoredRowLoad(SqlStatementContext context, SqlTable table)
{
    private static readonly SqlLiteralKind[] ClockLiterals = [SqlLiteralKind.CurrentTime, SqlLiteralKind.CurrentDate, SqlLiteralKind.CurrentTimestamp];
    private static readonly SqlUnaryOperator[] Signs = [SqlUnaryOperator.Negate, SqlUnaryOperator.Positive];

    private readonly int[] recordPositions = RecordPositionsOf(table);
    private readonly SqlValue?[] defaults = new SqlValue?[table.Columns.Count];

    /// <summary>Stores each row under its rowid, with its columns' affinities; a rowid given twice keeps the later row.</summary>
    /// <param name="rows">The rows, each with any number of values.</param>
    /// <returns>How many rows were given.</returns>
    /// <exception cref="SqlException">
    /// An expression of a UNIQUE index fails for a row, or <c>non-INT value in t.a</c>, in a STRICT table. That row is not stored.
    /// </exception>
    internal int Load(IEnumerable<SqlTableRow> rows)
    {
        int loaded = 0;
        foreach (SqlTableRow stored in rows)
        {
            SqlValue[] row = OneValuePerColumn(stored.Values);
            SqlStrictType.RequireStored(table, row);
            SqlStoredRows.StoreAsRead(table, stored.RowId, row);
            Put(stored.RowId, row);
            loaded++;
        }

        if (table.LargestRowId is long largest)
        {
            SqlSequence.Note(context.Catalogue, table, largest);
        }

        return loaded;
    }

    // fileformat2.html 2.1: a record may be short, after ALTER TABLE ADD COLUMN; the columns it lacks take their defaults.
    // SQLite ignores values past the last column (observed). A STORED column a record lacks is NULL (observed), and a VIRTUAL
    // one, which no record has, stays null here until it is read.
    private SqlValue[] OneValuePerColumn(IReadOnlyList<SqlValue> values)
    {
        SqlValue[] row = new SqlValue[recordPositions.Length];
        for (int column = 0; column < row.Length; column++)
        {
            if (recordPositions[column] is int position and >= 0)
            {
                row[column] = position < values.Count ? values[position] : defaults[column] ??= DefaultOf(column);
            }
        }

        return row;
    }

    // Where a record has each column's value: records leave out the VIRTUAL ones (fileformat2.html 2.1), which are at -1.
    private static int[] RecordPositionsOf(SqlTable table)
    {
        int next = 0;
        return [.. table.Columns.Select(column => column.IsVirtual ? -1 : next++)];
    }

    // Observed: SQLite reads a missing value as NULL when the DEFAULT is anything but a constant. ALTER TABLE ADD COLUMN
    // refuses such a DEFAULT, so only a schema edited by hand has one, and it may be slow or fail: it is never evaluated.
    private SqlValue DefaultOf(int column) =>
        table.Columns[column].Default is SqlExpression value && IsConstant(value) ? SqlDefaultValues.Of(context, table, column) : SqlValue.Null;

    // Observed: a literal other than CURRENT_TIME and its kin, and a sign or CAST of a constant. The only column names a
    // DEFAULT may hold are TRUE and FALSE.
    private static bool IsConstant(SqlExpression expression) => expression switch
    {
        SqlLiteralExpression literal => !ClockLiterals.Contains(literal.Kind),
        SqlColumnExpression => true,
        SqlUnaryExpression unary => Signs.Contains(unary.Operator) && IsConstant(unary.Operand),
        SqlCastExpression cast => IsConstant(cast.Operand),
        _ => false,
    };

    private void Put(long rowId, SqlValue[] row)
    {
        try
        {
            context.Catalogue.PutRow(table, rowId, row);
        }
        catch (SqlException)
        {
            // An index's expression failed after the row was stored and before anything was recorded that would undo it.
            table.Remove(rowId);
            throw;
        }
    }
}

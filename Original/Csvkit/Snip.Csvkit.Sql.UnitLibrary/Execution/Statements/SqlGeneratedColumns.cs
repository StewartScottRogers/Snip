using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// Computes a table's generated columns (<c>gencol.html</c>). Writing a row computes all of them, VIRTUAL ones too, so an
/// expression that fails keeps the row out. A row read from a database file has only its STORED ones, and the place of a
/// VIRTUAL one in it is null until something reads it: a column no statement reads costs nothing and cannot fail
/// (observed). Each is computed after the generated columns it reads.
/// </summary>
internal sealed class SqlGeneratedColumns
{
    private readonly SqlStatementContext context;
    private readonly SqlTable table;
    private readonly int[][] virtualColumnsReadBy;
    private readonly int[] writeOrder;
    private readonly string? columnThatCannotBeWritten;

    /// <summary>Plans the order the columns are computed in.</summary>
    /// <param name="context">Evaluates the expressions.</param>
    /// <param name="table">The table, whose generated columns' names are checked already.</param>
    /// <exception cref="SqlException">
    /// VIRTUAL columns read one another in a circle: <c>generated column loop on "b"</c>. A circle through a STORED column is
    /// no error until a row is written (observed).
    /// </exception>
    internal SqlGeneratedColumns(SqlStatementContext context, SqlTable table)
    {
        this.context = context;
        this.table = table;
        int[][] generatedColumnsReadBy = ReferencesOf(table);
        virtualColumnsReadBy = [.. generatedColumnsReadBy.Select(read => read.Where(column => table.Columns[column].IsVirtual).ToArray())];
        RequireNoVirtualLoop();
        (writeOrder, int stuck) = WriteOrderOf(table, generatedColumnsReadBy);
        columnThatCannotBeWritten = stuck < 0 ? null : table.Columns[stuck].Name;
    }

    /// <summary>Holds a statement that writes rows to a table whose columns can be computed, even when it has no row to write.</summary>
    /// <exception cref="SqlException"><c>generated column loop on "b"</c>, naming the last column that cannot be computed (observed).</exception>
    internal void RequireWritable()
    {
        if (columnThatCannotBeWritten is not null)
        {
            throw LoopOn(columnThatCannotBeWritten);
        }
    }

    /// <summary>Computes every generated column of a row about to be written from its other values, which have their columns' affinities.</summary>
    /// <exception cref="SqlException">An expression fails for the row.</exception>
    internal void ComputeAll(SqlValue[] row)
    {
        foreach (int column in writeOrder)
        {
            row[column] = Compute(row, column);
        }
    }

    /// <summary>
    /// Reads a VIRTUAL column whose place in a row is still null, and keeps it and those it reads in their places.
    /// </summary>
    /// <param name="row">A row that holds the table's values side by side, and perhaps other tables'.</param>
    /// <param name="offset">Where the table's first column is in the row.</param>
    /// <param name="column">The column.</param>
    /// <exception cref="SqlException">An expression fails for the row.</exception>
    internal SqlValue Read(SqlValue[] row, int offset, int column)
    {
        SqlValue[] own = row[offset..(offset + table.Columns.Count)];
        foreach (int needed in InOrder(column, candidate => own[candidate] is not null))
        {
            own[needed] = Compute(own, needed);
            row[offset + needed] = own[needed];
        }

        return own[column];
    }

    private static SqlException LoopOn(string column) => new($"generated column loop on \"{column}\"");

    private SqlValue Compute(SqlValue[] row, int column)
    {
        SqlColumnSchema schema = table.Columns[column];
        SqlTableRowScope scope = new(context, table, null, 0, row) { DeterministicPlace = "a generated column" };
        return SqlAffinityConversion.Apply(context.Evaluator.Evaluate(schema.Generated!, scope), schema.Affinity);
    }

    // The generated columns each column's expression reads.
    private static int[][] ReferencesOf(SqlTable table)
    {
        Dictionary<string, int> generated = new(SqlNameComparer.Instance);
        for (int column = 0; column < table.Columns.Count; column++)
        {
            if (table.Columns[column].IsGenerated)
            {
                generated.Add(table.Columns[column].Name, column);
            }
        }

        return [.. table.Columns.Select(column => ColumnsIn(column.Generated, generated))];
    }

    private static int[] ColumnsIn(SqlExpression? expression, Dictionary<string, int> generated) => expression is null
        ? []
        : [.. SqlExpressionRules.Nodes(expression)
            .OfType<SqlColumnExpression>()
            .Where(name => generated.ContainsKey(name.Name))
            .Select(name => generated[name.Name])
            .Distinct()];

    // Observed: SQLite computes in declared order whatever waits for nothing, and goes round again while that gets it further.
    // What is left then waits for itself, and the last of it is what the error names, or -1.
    private static (int[] Order, int Stuck) WriteOrderOf(SqlTable table, int[][] generatedColumnsReadBy)
    {
        List<int> left = [.. Enumerable.Range(0, table.Columns.Count).Where(column => table.Columns[column].IsGenerated)];
        bool[] isComputed = new bool[table.Columns.Count];
        List<int> order = [];
        List<int> taken;
        do
        {
            taken = TakeComputable(left, generatedColumnsReadBy, isComputed);
            order.AddRange(taken);
        }
        while (taken.Count > 0);

        return ([.. order], left.Count > 0 ? left[^1] : -1);
    }

    // One round: takes from those left, in order, each that reads only computed columns, those taken just before it included.
    private static List<int> TakeComputable(List<int> left, int[][] generatedColumnsReadBy, bool[] isComputed)
    {
        List<int> taken = [];
        foreach (int column in left)
        {
            if (Array.TrueForAll(generatedColumnsReadBy[column], read => isComputed[read]))
            {
                isComputed[column] = true;
                taken.Add(column);
            }
        }

        left.RemoveAll(column => isComputed[column]);
        return taken;
    }

    // Observed: CREATE TABLE follows each VIRTUAL column from the last one back, and names the first it comes to twice.
    private void RequireNoVirtualLoop()
    {
        bool[] followed = new bool[table.Columns.Count];
        for (int column = table.Columns.Count - 1; column >= 0; column--)
        {
            if (table.Columns[column].IsVirtual && !followed[column])
            {
                foreach (int needed in InOrder(column, candidate => followed[candidate]))
                {
                    followed[needed] = true;
                }
            }
        }
    }

    /// <summary>
    /// A VIRTUAL column after those it reads and has not got, each given once and to be ready before the next is asked for.
    /// It keeps its own stack, as a file may hold a chain of any length.
    /// </summary>
    private IEnumerable<int> InOrder(int column, Func<int, bool> isReady)
    {
        HashSet<int> waiting = [column];
        Stack<(int Column, int Next)> path = new([(column, 0)]);
        while (path.TryPop(out (int Column, int Next) step))
        {
            int[] read = virtualColumnsReadBy[step.Column];
            int next = step.Next;
            while (next < read.Length && isReady(read[next]))
            {
                next++;
            }

            if (next == read.Length)
            {
                yield return step.Column;
                continue;
            }

            path.Push((step.Column, next));
            path.Push((read[next], 0));
            if (!waiting.Add(read[next]))
            {
                throw LoopOn(table.Columns[read[next]].Name);
            }
        }
    }
}

using Snip.Csvkit.Sql.Evaluation;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// The rows of the subqueries of an UPDATE that fires triggers. Observed: one that reads no column of the row updated runs once, for
/// the first row, whatever the triggers change after that; any other runs again for each row and sees what they changed.
/// </summary>
internal sealed class SqlKeptSubqueries
{
    private readonly Dictionary<object, SqlSubqueryResult> kept = new(ReferenceEqualityComparer.Instance);

    /// <summary>The rows of a subquery.</summary>
    /// <param name="subquery">Its node in the statement's tree.</param>
    /// <param name="run">Runs it for the row updated, and says whether it read a column of it.</param>
    internal SqlSubqueryResult RowsOf(object subquery, Func<(SqlSubqueryResult Result, bool ReadsRow)> run)
    {
        if (kept.TryGetValue(subquery, out SqlSubqueryResult? result))
        {
            return result;
        }

        (result, bool readsRow) = run();
        if (!readsRow)
        {
            kept.Add(subquery, result);
        }

        return result;
    }
}

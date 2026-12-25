using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Evaluation;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>
/// The results of the subqueries in the expressions of an UPDATE or DO UPDATE, which writes rows between one use of them and the next. Observed
/// (sqlite3 3.50.4): one that reads nothing outside itself runs once, when it is first used, whatever is written after that, also
/// inside a subquery that runs again, a view or a common table expression; any other runs each time and sees what was written.
/// </summary>
internal sealed class SqlKeptSubqueries
{
    private readonly Dictionary<object, SqlSelectResult> kept = new(ReferenceEqualityComparer.Instance);
    private readonly SqlCorrelationCheck correlation = new();

    /// <summary>The result of a subquery, run now unless it was kept.</summary>
    /// <param name="node">Its node in the statement's tree.</param>
    /// <param name="select">The SELECT it runs.</param>
    /// <param name="executor">Runs it.</param>
    /// <param name="outer">The row it is used in, or null.</param>
    /// <exception cref="SqlException">SQLite would report an error.</exception>
    internal SqlSelectResult ResultOf(object node, SqlSelectStatement select, SqlSelectExecutor executor, ISqlEvaluationScope? outer)
    {
        if (kept.TryGetValue(node, out SqlSelectResult? result))
        {
            return result;
        }

        bool readsOutside = correlation.ReadsOutside(node, select, executor, outer);
        result = executor.Execute(select, outer);
        if (!readsOutside)
        {
            kept.Add(node, result);
        }

        return result;
    }
}

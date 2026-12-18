using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>
/// How a FROM clause's rows are produced: a nested loop in the order the sources are written, which is the order SQLite's
/// shell returns them in for these queries (observed, sqlite3 3.50.4); SQLite itself promises no order without ORDER BY.
/// </summary>
internal abstract class SqlJoinPlan
{
    /// <summary>The rows, each as wide as the whole FROM clause, NULL in the places of sources not yet joined.</summary>
    /// <param name="width">The whole FROM clause's width.</param>
    /// <param name="holds">Whether an ON condition holds for a row.</param>
    internal abstract IEnumerable<SqlValue[]> Rows(int width, Func<SqlExpression, SqlValue[], bool> holds);

    /// <summary>The ON conditions, left to right, as SQLite checks their names.</summary>
    internal abstract IEnumerable<SqlExpression> Conditions();
}

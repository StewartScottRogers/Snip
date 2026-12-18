using System.Globalization;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Evaluation;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>
/// Runs a VALUES body (<c>lang_select.html</c> section 6): one row per list, in order, its columns named
/// <c>column1</c>, <c>column2</c> and so on with no affinity (observed, sqlite3 3.50.4).
/// </summary>
internal static class SqlValuesRun
{
    /// <summary>Runs the body.</summary>
    internal static SqlSelectResult Run(SqlValuesBody values, SqlSelectExecutor executor, ISqlEvaluationScope? outer)
    {
        SqlSelectFrame scope = new(new SqlFrameContext(executor, SqlRelation.Empty, outer), []);
        IReadOnlyList<SqlValue>[] rows = [.. values.Rows.Select(row => (IReadOnlyList<SqlValue>)[.. row.Select(value => executor.Evaluator.Evaluate(value, scope))])];
        SqlSelectedColumn[] columns = [.. Enumerable.Range(1, values.Rows[0].Count)
            .Select(position => new SqlSelectedColumn(string.Create(CultureInfo.InvariantCulture, $"column{position}"), SqlAffinity.None, null, null))];
        return new SqlSelectResult(columns, rows);
    }
}

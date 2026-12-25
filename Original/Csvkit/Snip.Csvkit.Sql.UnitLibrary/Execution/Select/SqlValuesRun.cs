using System.Globalization;
using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Evaluation;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>
/// Runs a VALUES body (<c>lang_select.html</c> section 6): one row per list, in order, its columns named
/// <c>column1</c>, <c>column2</c> and so on with no affinity (observed, sqlite3 3.50.4). A single row runs as the SELECT
/// of its values with no FROM, so <c>VALUES (count(*))</c> is 1; in several rows an aggregate is
/// <c>misuse of aggregate: name()</c>, naming the last, once every name is checked (observed).
/// </summary>
internal static class SqlValuesRun
{
    /// <summary>Runs the body.</summary>
    internal static SqlSelectResult Run(SqlValuesBody values, SqlSelectExecutor executor, ISqlEvaluationScope? outer)
    {
        SqlSelectedColumn[] columns = [.. Enumerable.Range(1, values.Rows[0].Count)
            .Select(position => new SqlSelectedColumn(string.Create(CultureInfo.InvariantCulture, $"column{position}"), SqlAffinity.None, null, null))];
        return new SqlSelectResult(columns, values.Rows.Count == 1 ? RunAsSelect(values.Rows[0], executor, outer) : Evaluate(values, executor, outer));
    }

    private static IReadOnlyList<IReadOnlyList<SqlValue>> RunAsSelect(SqlList<SqlExpression> row, SqlSelectExecutor executor, ISqlEvaluationScope? outer)
    {
        SqlSelectCore core = new(false, [.. row.Select(value => (SqlResultColumn)new SqlExpressionResultColumn(value, null, string.Empty))], null, null, [], null);
        return SqlCoreRun.Run(core, new SqlSelectStatement([], core, [], null, null), executor, outer).Rows;
    }

    private static IReadOnlyList<SqlValue>[] Evaluate(SqlValuesBody values, SqlSelectExecutor executor, ISqlEvaluationScope? outer)
    {
        SqlSelectFrame scope = new(new SqlFrameContext(executor, SqlRelation.Empty, outer), []);
        SqlReferenceCheck check = executor.NewReferenceCheck();
        SqlSelectFrame resolver = scope.In(scope.Context with { ResolvesOnly = true });
        foreach (SqlExpression value in values.Rows.SelectMany(row => row))
        {
            check.Check(value, resolver, aggregatesAllowed: true);
        }

        if (check.SawAggregate)
        {
            throw new SqlException($"misuse of aggregate: {check.LastAggregate!.Name}()");
        }

        return executor.Environment.Correlation is not null ? [] : [.. values.Rows.Select(row => (IReadOnlyList<SqlValue>)[.. row.Select(value => executor.Evaluator.Evaluate(value, scope))])];
    }
}

using System.Diagnostics.CodeAnalysis;
using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Evaluation;
using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Compound;

/// <summary>
/// The tables a statement with a WITH clause reads (<c>lang_with.html</c> section 2, ordinary common table expressions):
/// an unqualified name that a common table expression has (ASCII case ignored) is that expression, ahead of any table of
/// the name; anything else is the enclosing statement's. Each expression runs the first time it is read, so one that is never read
/// raises nothing, and then again only once the statement has written to what it reads; one that is <c>MATERIALIZED</c> runs once
/// for the statement (observed, sqlite3 3.50.4). It may read the
/// others, before or after it; reading itself, directly or through another, is <c>circular reference: name</c>; a column
/// list of another width than its SELECT is <c>table name has N values for M columns</c> (observed).
/// </summary>
/// <param name="with">The common table expressions.</param>
/// <param name="executor">The executor of the statement that has the WITH clause.</param>
/// <param name="outer">The row of the statement that one is a subquery of, or null.</param>
internal sealed class SqlCommonTables(SqlList<SqlCommonTableExpression> with, SqlSelectExecutor executor, ISqlEvaluationScope? outer) : ITableSource
{
    private readonly Dictionary<int, SqlKeptContents> read = [];
    private readonly HashSet<int> running = [];

    /// <inheritdoc/>
    public bool TryFindTable(SqlQualifiedName name, [NotNullWhen(true)] out SqlTableContents? table)
    {
        ArgumentNullException.ThrowIfNull(name);
        int index = name.Schema is null ? with.ToList().FindIndex(expression => SqlNames.Match(expression.Name, name.Name)) : -1;
        if (index < 0)
        {
            return executor.Environment.Tables.TryFindTable(name, out table);
        }

        table = ContentsOf(index);
        return true;
    }

    private SqlTableContents ContentsOf(int index)
    {
        SqlKeptContents contents = executor.Environment.Reads.Of(read.GetValueOrDefault(index), () => Run(with[index], index));
        read[index] = contents;
        return contents.Contents;
    }

    private SqlTableContents Run(SqlCommonTableExpression expression, int index)
    {
        if (!running.Add(index))
        {
            throw new SqlException($"circular reference: {expression.Name}");
        }

        try
        {
            SqlSelectResult result = ResultOf(expression);
            return new SqlTableContents(ColumnsOf(expression, result), result.Rows);
        }
        finally
        {
            running.Remove(index);
        }
    }

    private SqlSelectResult ResultOf(SqlCommonTableExpression expression)
    {
        SqlSelectExecutor runner = new(executor.Environment with { Tables = this });
        return expression.Materialization == SqlMaterialization.Materialized && runner.Environment.Subqueries is SqlKeptSubqueries kept
            ? kept.ResultOf(expression, expression.Select, runner, outer)
            : runner.Execute(expression.Select, outer);
    }

    private static SqlTableColumn[] ColumnsOf(SqlCommonTableExpression expression, SqlSelectResult result)
    {
        if (expression.Columns.Count > 0 && expression.Columns.Count != result.Columns.Count)
        {
            throw new SqlException($"table {expression.Name} has {result.Columns.Count} values for {expression.Columns.Count} columns");
        }

        string[] names = expression.Columns.Count > 0 ? [.. expression.Columns] : SqlColumnNames.MakeUnique(result.Columns.Select(column => column.SourceName));
        return [.. result.Columns.Select((column, index) => new SqlTableColumn(names[index], column.Affinity, column.FindCollation() ?? SqlCollations.Binary))];
    }
}

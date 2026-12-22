using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Evaluation;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>
/// Runs a SELECT over in-memory tables as SQLite 3.50.4 does (sqlite.org <c>lang_select.html</c>): FROM with tables,
/// aliases, subqueries and inner, LEFT, RIGHT, FULL, CROSS and NATURAL joins with ON and USING; WHERE; the result
/// columns and their names; DISTINCT; ORDER BY; LIMIT and OFFSET; VALUES; and subqueries in expressions, correlated or
/// not. GROUP BY, HAVING and aggregates, compound selects and WITH run through the stages
/// <see cref="SqlSelectEnvironment"/> plugs in, and are refused when none is. Errors are <see cref="SqlException"/>s
/// with SQLite's text.
/// </summary>
public sealed class SqlSelectExecutor
{
    /// <summary>The error for a compound select when no stage runs one.</summary>
    internal const string CompoundNotSupported = "UNION, INTERSECT and EXCEPT are not supported yet";

    /// <summary>The error for a WITH clause when no stage binds one.</summary>
    internal const string WithNotSupported = "WITH is not supported yet";

    /// <summary>Creates an executor over an environment.</summary>
    /// <param name="environment">The tables, functions, parameters, time and plugged-in stages.</param>
    public SqlSelectExecutor(SqlSelectEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(environment);
        Environment = environment;
        Evaluator = new SqlExpressionEvaluator(environment.Functions);
    }

    /// <summary>The tables, functions, parameters, time and plugged-in stages.</summary>
    public SqlSelectEnvironment Environment { get; }

    /// <summary>The evaluator every expression goes through.</summary>
    internal SqlExpressionEvaluator Evaluator { get; }

    /// <summary>Runs a SELECT statement.</summary>
    /// <param name="select">The statement.</param>
    /// <returns>Its columns and rows.</returns>
    /// <exception cref="SqlException">SQLite would report an error, such as <c>no such table: t</c>.</exception>
    public SqlSelectResult Execute(SqlSelectStatement select) => SqlDeepStack.Run(() => Execute(select, null));

    /// <summary>Runs a SELECT statement as a subquery of the statement whose row is <paramref name="outer"/>.</summary>
    /// <param name="select">The statement.</param>
    /// <param name="outer">The outer statement's row, whose columns a correlated subquery reads, or null.</param>
    /// <returns>Its columns and rows.</returns>
    /// <exception cref="SqlException">SQLite would report an error.</exception>
    public SqlSelectResult Execute(SqlSelectStatement select, ISqlEvaluationScope? outer)
    {
        ArgumentNullException.ThrowIfNull(select);
        if (select.With.Count > 0)
        {
            return ExecuteWith(select, outer);
        }

        return select.Body switch
        {
            SqlSelectCore core => SqlCoreRun.Run(core, select, this, outer),
            SqlValuesBody values => SqlValuesRun.Run(values, this, outer),
            _ => (Environment.Compounds ?? throw new SqlException(CompoundNotSupported)).Run(select, this, outer),
        };
    }

    /// <summary>Runs one body on its own, without ORDER BY or LIMIT: a part of a compound select.</summary>
    /// <param name="body">The body.</param>
    /// <param name="outer">The outer statement's row, or null.</param>
    /// <returns>Its columns and rows.</returns>
    /// <exception cref="SqlException">SQLite would report an error.</exception>
    public SqlSelectResult ExecuteBody(SqlSelectBody body, ISqlEvaluationScope? outer) => Execute(new SqlSelectStatement([], body, [], null, null), outer);

    private SqlSelectResult ExecuteWith(SqlSelectStatement select, ISqlEvaluationScope? outer)
    {
        ISqlCommonTableBinder binder = Environment.CommonTables ?? throw new SqlException(WithNotSupported);
        ITableSource tables = binder.Bind(select.With, this, outer);
        return new SqlSelectExecutor(Environment with { Tables = tables }).Execute(select with { With = [] }, outer);
    }
}

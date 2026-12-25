using Snip.Csvkit.Sql.Ast.Expressions;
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

    /// <summary>The SELECT that reads the right of <c>x IN table</c>: <c>SELECT * FROM table</c> (<c>lang_expr.html</c> section 8).</summary>
    internal static SqlSelectStatement EveryRowOf(SqlInTableExpression expression)
    {
        ArgumentNullException.ThrowIfNull(expression);
        SqlTableSource source = expression.Arguments is null
            ? new SqlTableReference(expression.Table, null)
            : new SqlTableFunctionSource(expression.Table, expression.Arguments, null);
        return new SqlSelectStatement([], new SqlSelectCore(false, [new SqlStarResultColumn(null)], source, null, [], null), [], null, null);
    }

    /// <summary>Runs a subquery in an expression, or gives what was kept of it.</summary>
    /// <param name="select">The subquery.</param>
    /// <param name="scope">The row its expression is evaluated for.</param>
    internal SqlSubqueryResult RunSubquery(SqlSelectStatement select, ISqlEvaluationScope scope) => ResultOf(select, select, scope);

    /// <summary>Reads the right of <c>x IN table</c>, or gives what was kept of it.</summary>
    /// <param name="expression">The IN expression.</param>
    /// <param name="scope">The row it is evaluated for.</param>
    internal SqlSubqueryResult ReadTable(SqlInTableExpression expression, ISqlEvaluationScope scope) => ResultOf(expression, EveryRowOf(expression), scope);

    /// <summary>What checks the names of a SELECT that is planned, those in its subqueries too when their correlation is asked for.</summary>
    internal SqlReferenceCheck NewReferenceCheck() =>
        new(Environment.Functions, Environment.Correlation is SqlCorrelationCheck correlation ? (expression, scope) => correlation.Visit(expression, this, scope) : null);

    private SqlSubqueryResult ResultOf(object node, SqlSelectStatement select, ISqlEvaluationScope scope) =>
        (Environment.Subqueries is SqlKeptSubqueries kept ? kept.ResultOf(node, select, this, scope) : Execute(select, scope)).ToSubqueryResult();

    private SqlSelectResult ExecuteWith(SqlSelectStatement select, ISqlEvaluationScope? outer)
    {
        ISqlCommonTableBinder binder = Environment.CommonTables ?? throw new SqlException(WithNotSupported);
        ITableSource tables = binder.Bind(select.With, this, outer);
        return new SqlSelectExecutor(Environment with { Tables = tables }).Execute(select with { With = [] }, outer);
    }
}

using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Evaluation;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>Makes a WITH clause's common table expressions (<c>lang_with.html</c>) visible to the statement that has it.</summary>
public interface ISqlCommonTableBinder
{
    /// <summary>The tables the statement reads: its common table expressions over <see cref="SqlSelectEnvironment.Tables"/>.</summary>
    /// <param name="with">The common table expressions.</param>
    /// <param name="executor">The executor running the statement, to run each expression with.</param>
    /// <param name="outer">The row of the statement this one is a subquery of, or null.</param>
    /// <returns>The tables, the common table expressions first.</returns>
    ITableSource Bind(SqlList<SqlCommonTableExpression> with, SqlSelectExecutor executor, ISqlEvaluationScope? outer);
}

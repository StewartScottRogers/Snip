using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Evaluation;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>
/// Runs a SELECT whose body is a compound select (<c>lang_select.html</c> section 3), its ORDER BY and LIMIT included.
/// <see cref="SqlSelectExecutor.ExecuteBody"/> runs each part.
/// </summary>
public interface ISqlCompoundRunner
{
    /// <summary>Runs the statement.</summary>
    /// <param name="select">The statement, whose body is a <see cref="SqlCompoundSelect"/>.</param>
    /// <param name="executor">The executor, to run each part with.</param>
    /// <param name="outer">The row of the statement this one is a subquery of, or null.</param>
    /// <returns>The result.</returns>
    SqlSelectResult Run(SqlSelectStatement select, SqlSelectExecutor executor, ISqlEvaluationScope? outer);
}

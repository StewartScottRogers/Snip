using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Evaluation;
using Snip.Csvkit.Sql.Execution.Select;

namespace Snip.Csvkit.Sql.Execution.Compound;

/// <summary>
/// The <see cref="ISqlCommonTableBinder"/> for ordinary (non-recursive) WITH clauses (<c>lang_with.html</c>): the
/// statement reads its common table expressions as tables (<see cref="SqlCommonTables"/>), so one can be read twice, by
/// a join or a subquery, correlated or not. <c>WITH RECURSIVE</c> is refused by the parser.
/// </summary>
public sealed class SqlCommonTableBinder : ISqlCommonTableBinder
{
    /// <inheritdoc/>
    public ITableSource Bind(SqlList<SqlCommonTableExpression> with, SqlSelectExecutor executor, ISqlEvaluationScope? outer)
    {
        ArgumentNullException.ThrowIfNull(with);
        ArgumentNullException.ThrowIfNull(executor);
        return new SqlCommonTables(with, executor, outer);
    }
}

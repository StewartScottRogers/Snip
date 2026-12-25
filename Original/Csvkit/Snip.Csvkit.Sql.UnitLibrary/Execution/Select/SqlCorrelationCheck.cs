using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Evaluation;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>
/// Finds whether a subquery names a column outside itself, by looking up every name in it as its SELECTs are planned, without
/// running them. What a run happens to read would not do: a branch of a CASE that is not taken may name one.
/// </summary>
internal sealed class SqlCorrelationCheck
{
    private readonly Dictionary<object, bool> readsOutside = new(ReferenceEqualityComparer.Instance);

    /// <summary>Whether a subquery names a column outside itself; true as well when a name in it cannot be looked up.</summary>
    /// <param name="node">Its node in the statement's tree.</param>
    /// <param name="select">The SELECT it runs.</param>
    /// <param name="executor">The executor that is to run it.</param>
    /// <param name="outer">The row it is used in, or null.</param>
    internal bool ReadsOutside(object node, SqlSelectStatement select, SqlSelectExecutor executor, ISqlEvaluationScope? outer)
    {
        if (!readsOutside.TryGetValue(node, out bool reads))
        {
            try
            {
                Plan(node, select, new SqlSelectExecutor(executor.Environment with { Subqueries = null, Correlation = this }), outer);
                reads = readsOutside[node];
            }
            catch (SqlException)
            {
                readsOutside[node] = reads = true;
            }
        }

        return reads;
    }

    /// <summary>Looks up the names of the subquery that an expression is or holds on the right of its IN, if any.</summary>
    /// <param name="expression">The expression.</param>
    /// <param name="executor">The executor planning the SELECT the expression is in.</param>
    /// <param name="scope">Where the expression's names are looked up.</param>
    internal void Visit(SqlExpression expression, SqlSelectExecutor executor, ISqlEvaluationScope scope)
    {
        SqlSelectStatement? select = expression switch
        {
            SqlSubqueryExpression subquery => subquery.Select,
            SqlExistsExpression exists => exists.Select,
            SqlInSelectExpression membership => membership.Select,
            _ => null,
        };
        if (select is not null)
        {
            Plan(select, select, executor, scope);
        }
        else if (expression is SqlInTableExpression table)
        {
            Plan(table, SqlSelectExecutor.EveryRowOf(table), executor, scope);
        }
    }

    // A frame of no columns stands between the subquery and what is around it, and sees each name that gets through.
    private void Plan(object node, SqlSelectStatement select, SqlSelectExecutor executor, ISqlEvaluationScope? outer)
    {
        bool reads = false;
        SqlFrameContext border = new(executor, SqlRelation.Empty, outer) { OuterRead = () => reads = true };
        executor.Execute(select, new SqlSelectFrame(border, []));
        readsOutside[node] = reads;
    }
}

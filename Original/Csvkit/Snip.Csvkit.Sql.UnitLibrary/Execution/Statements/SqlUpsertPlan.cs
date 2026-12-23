using Snip.Csvkit.Sql.Ast.Statements;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// An INSERT's ON CONFLICT clauses (<c>lang_upsert.html</c>), each matched to what it says must be unique. Observed: the
/// constraints with a clause of their own are checked first, in the clauses' order, then the others as ever, which the
/// clause without a target, if there is one, acts on. Of two clauses for one constraint the first counts. A clause that can never act
/// (no constraint left for it, or a rowid SQLite chooses itself) is not checked past its target.
/// </summary>
internal sealed class SqlUpsertPlan
{
    private readonly Dictionary<SqlUniqueConstraint, SqlUpsertAction> actions = [];
    private readonly SqlUpsertAction? otherAction;

    /// <summary>Matches and checks the clauses.</summary>
    /// <param name="context">The statement.</param>
    /// <param name="table">The table inserted into.</param>
    /// <param name="insert">The INSERT.</param>
    /// <param name="givesRowId">Whether the INSERT gives a value for the rowid.</param>
    /// <exception cref="SqlException"><c>ON CONFLICT clause does not match any PRIMARY KEY or UNIQUE constraint</c>, or a name does not resolve.</exception>
    internal SqlUpsertPlan(SqlStatementContext context, SqlTable table, SqlInsertStatement insert, bool givesRowId)
    {
        SqlUpsertTarget targets = new(context, table, insert.Alias);
        (SqlUpsertClause Clause, SqlUniqueConstraint? Constraint)[] matched =
            [.. insert.Upserts.Select(clause => (clause, clause.Target.Count == 0 ? (SqlUniqueConstraint?)null : targets.ConstraintOf(clause)))];
        SqlUniqueConstraint[] canFail = [.. SqlUniqueConstraint.InCheckOrder(table).Where(constraint => givesRowId || constraint != SqlUniqueConstraint.RowId)];
        List<SqlUniqueConstraint> order = [];
        foreach ((SqlUpsertClause clause, SqlUniqueConstraint? constraint) in matched)
        {
            SqlUniqueConstraint[] left = [.. canFail.Except(order)];
            if (constraint is null && left.Length > 0)
            {
                otherAction = new SqlUpsertAction(context, table, insert.Alias, clause);
            }
            else if (constraint is SqlUniqueConstraint target && left.Contains(target))
            {
                actions.Add(target, new SqlUpsertAction(context, table, insert.Alias, clause));
                order.Add(target);
            }
        }

        CheckOrder = [.. order, .. canFail.Except(order)];
    }

    /// <summary>What must be unique, in the order it is checked.</summary>
    internal IReadOnlyList<SqlUniqueConstraint> CheckOrder { get; }

    /// <summary>What to do when a constraint fails, or null for the constraint's own resolution.</summary>
    internal SqlUpsertAction? ActionFor(SqlUniqueConstraint constraint) => actions.GetValueOrDefault(constraint, otherAction!);
}

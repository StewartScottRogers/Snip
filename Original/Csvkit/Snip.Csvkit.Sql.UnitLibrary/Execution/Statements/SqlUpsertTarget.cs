using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Execution.Select;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// Finds the constraint an ON CONFLICT target names (<c>lang_upsert.html</c>): the rowid, or the UNIQUE or PRIMARY KEY
/// constraint or index with the same terms in any order. Observed: a term without COLLATE matches any collation; a partial
/// index matches only a target with the same WHERE, and a WHERE matters to no other; <c>+a</c> is not <c>a</c>. Of two that
/// match, it is the one checked first.
/// </summary>
internal sealed class SqlUpsertTarget(SqlStatementContext context, SqlTable table, string? alias)
{
    private readonly SqlReferenceCheck references = new(context.Select.Environment.Functions);
    private readonly SqlTableRowScope names = new(context, table, alias, 0, null);

    /// <summary>The constraint a clause's target names.</summary>
    /// <exception cref="SqlException">A name does not resolve, or nothing unique has the target's terms.</exception>
    internal SqlUniqueConstraint ConstraintOf(SqlUpsertClause clause)
    {
        CheckNames(clause);
        return NamesRowId(clause)
            ? SqlUniqueConstraint.RowId
            : FindIndex(clause) is SqlUniqueIndex unique
                ? new SqlUniqueConstraint(unique)
                : throw new SqlException("ON CONFLICT clause does not match any PRIMARY KEY or UNIQUE constraint");
    }

    private void CheckNames(SqlUpsertClause clause)
    {
        foreach (SqlIndexedColumn term in clause.Target)
        {
            references.Check(term.Expression, names, false);
        }

        references.Check(clause.TargetWhere, names, false);
    }

    private SqlUniqueIndex? FindIndex(SqlUpsertClause clause)
    {
        SqlIndex[] indexes = [.. context.Catalogue.IndexesOf(table).Select(owned => owned.Index)];
        return table.UniqueIndexesInCheckOrder.FirstOrDefault(unique => Names(clause, Array.Find(indexes, index => index.Unique == unique)!.Keys));
    }

    private bool NamesRowId(SqlUpsertClause clause) =>
        clause.Target.Count == 1 && clause.Target[0].Expression is SqlColumnExpression name && IsRowId(name.Name);

    private bool IsRowId(string name) => table.IsRowIdName(name) || (table.Key.AliasColumn is int column && table.FindColumn(name) == column);

    private bool Names(SqlUpsertClause clause, SqlIndexKeys keys) =>
        keys.Parts.Count == clause.Target.Count
        && (keys.Where is null || (clause.TargetWhere is not null && SqlSameExpression.In(table, keys.Where, clause.TargetWhere)))
        && keys.Parts.All(part => clause.Target.Any(term => IsSameTerm(part, term)));

    private bool IsSameTerm(SqlIndexPart part, SqlIndexedColumn term)
    {
        (SqlExpression expression, string? collation) = SqlExpressionRules.WithoutCollate(term.Expression);
        return (collation is null || SqlNameComparer.Instance.Equals(collation, part.Collation.Name))
            && SqlSameExpression.In(table, part.Expression, expression);
    }
}

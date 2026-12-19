using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Evaluation;

/// <summary>
/// The collating sequence a comparison uses (sqlite.org <c>datatype3.html</c> section 7.1): an explicit <c>COLLATE</c>
/// anywhere in either operand, the left operand's first; else the collation of an operand that is a column, the left
/// one's first; else BINARY. The name is looked up only here, when a comparison needs it, so <c>1 COLLATE foo</c>
/// alone is no error (observed, sqlite3 3.50.4).
/// </summary>
internal static class SqlComparisonCollation
{
    /// <summary>The collation comparing <paramref name="left"/> with <paramref name="right"/>.</summary>
    /// <exception cref="SqlException">The explicit collation is not one SQLite knows.</exception>
    internal static SqlCollation Choose(SqlOperand left, SqlOperand right)
    {
        string? explicitName = ExplicitName(left.Expression) ?? ExplicitName(right.Expression);
        return explicitName is not null
            ? SqlCollations.Find(explicitName)
            : left.ColumnCollation ?? right.ColumnCollation ?? SqlCollations.Binary;
    }

    /// <summary>
    /// The explicit collation of an expression: its own when it is a COLLATE (so the outer of two nested ones wins,
    /// observed), else the first found in its subexpressions, left to right; null when it has none.
    /// </summary>
    internal static string? ExplicitName(SqlExpression? expression)
    {
        if (expression is null)
        {
            return null;
        }

        if (expression is SqlCollateExpression collate)
        {
            return collate.Collation;
        }

        return SqlExpressionChildren.Of(expression).Select(ExplicitName).FirstOrDefault(name => name is not null);
    }
}

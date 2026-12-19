using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Evaluation;

/// <summary>
/// One operand of a comparison, evaluated: its value with the affinity (<c>datatype3.html</c> section 3.2) and column
/// collation (section 7.1) a comparison needs.
/// </summary>
/// <param name="Expression">
/// The expression it came from, searched for an explicit <c>COLLATE</c>, or null when its collation may not count (a
/// value in an IN list of two or more, a row of a subquery).
/// </param>
/// <param name="Value">The value.</param>
/// <param name="Affinity">Its affinity: a column's, a CAST's type's, or none.</param>
/// <param name="ColumnCollation">
/// The collation of the column it is, through unary <c>+</c>, CAST and COLLATE, or null when it is not a column.
/// </param>
internal sealed record SqlOperand(SqlExpression? Expression, SqlValue Value, SqlAffinity Affinity, SqlCollation? ColumnCollation)
{
    /// <summary>An operand with no affinity and no column collation.</summary>
    internal static SqlOperand Plain(SqlExpression? expression, SqlValue value) => new(expression, value, SqlAffinity.None, null);
}

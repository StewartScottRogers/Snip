using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>One ORDER BY term, planned: what it sorts by, with which collation, which way, and where NULLs go.</summary>
/// <param name="ResultIndex">The result column it names by ordinal or alias, or null.</param>
/// <param name="Expression">The expression it sorts by when it names no result column, or null.</param>
/// <param name="Comparer">SQLite's order under the term's collation.</param>
/// <param name="Term">The term as written, for its direction and NULLS clause.</param>
internal sealed record SqlOrderingTermPlan(int? ResultIndex, SqlExpression? Expression, SqlValueComparer Comparer, SqlOrderingTerm Term)
{
    /// <summary>
    /// Compares two rows' keys for this term (<c>lang_select.html</c> section 4): NULLs first ascending and last
    /// descending unless NULLS FIRST or NULLS LAST says otherwise.
    /// </summary>
    internal int Compare(SqlValue x, SqlValue y)
    {
        if (x.IsNull || y.IsNull)
        {
            int nullOrder = x.IsNull.CompareTo(y.IsNull);
            return NullsFirst ? -nullOrder : nullOrder;
        }

        int order = Comparer.Compare(x, y);
        return Term.Direction == SqlSortDirection.Descending ? -order : order;
    }

    private bool NullsFirst => Term.Nulls == SqlNullsOrder.First
        || (Term.Nulls == SqlNullsOrder.Default && Term.Direction == SqlSortDirection.Ascending);
}

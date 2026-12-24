using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>How one term of an index orders its entries.</summary>
/// <param name="Collation">The collation of the term's text.</param>
/// <param name="IsDescending">Whether the term is DESC.</param>
public sealed record SqlIndexTerm(SqlCollation Collation, bool IsDescending)
{
    /// <summary>The order of two entries, or of two keys, by their first values, one for each term; 0 when they are equal.</summary>
    internal static int Compare(IReadOnlyList<SqlIndexTerm> terms, IReadOnlyList<SqlValue> left, IReadOnlyList<SqlValue> right)
    {
        for (int position = 0; position < terms.Count; position++)
        {
            int order = new SqlValueComparer(terms[position].Collation).Compare(left[position], right[position]);
            if (order != 0)
            {
                return terms[position].IsDescending ? -order : order;
            }
        }

        return 0;
    }
}

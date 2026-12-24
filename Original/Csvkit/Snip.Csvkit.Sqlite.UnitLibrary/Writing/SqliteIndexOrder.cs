using System.Text;
using Snip.Csvkit.Sql.Execution.Statements;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sqlite.Writing;

/// <summary>
/// The order an index b-tree holds its records in, in a file of a given text encoding: an index's entries, or a WITHOUT ROWID
/// table's rows. BINARY compares text's bytes in the file's encoding, so a UTF-16 file's order is not the UTF-8 one a session
/// keeps; NOCASE and RTRIM compare UTF-8 in every file (observed).
/// </summary>
internal static class SqliteIndexOrder
{
    /// <summary>The index's entries in the file's order.</summary>
    internal static IEnumerable<IReadOnlyList<SqlValue>> EntriesOf(SqlSchemaIndex index, Encoding textEncoding) =>
        InOrder(index.Terms, index.Entries.Select(entry => entry.Values), textEncoding);

    /// <summary>A WITHOUT ROWID table's rows in the file's order.</summary>
    /// <param name="keyTerms">The table's <see cref="SqlSchemaTable.KeyTerms"/>.</param>
    /// <param name="table">The table.</param>
    /// <param name="textEncoding">The file's text encoding.</param>
    internal static IEnumerable<IReadOnlyList<SqlValue>> RowsOf(IReadOnlyList<SqlIndexTerm> keyTerms, SqlSchemaTable table, Encoding textEncoding) =>
        InOrder(keyTerms, table.Rows.Select(row => row.Values), textEncoding);

    // Both come in the order of UTF-8.
    private static IEnumerable<IReadOnlyList<SqlValue>> InOrder(IReadOnlyList<SqlIndexTerm> terms, IEnumerable<IReadOnlyList<SqlValue>> records, Encoding textEncoding) =>
        textEncoding is UTF8Encoding ? records : records.OrderBy(record => record, Comparer<IReadOnlyList<SqlValue>>.Create((left, right) => Compare(terms, left, right, textEncoding)));

    /// <summary>The order of two records by their first values, one for each term; 0 when those are equal.</summary>
    internal static int Compare(IReadOnlyList<SqlIndexTerm> terms, IReadOnlyList<SqlValue> left, IReadOnlyList<SqlValue> right, Encoding textEncoding)
    {
        for (int position = 0; position < terms.Count; position++)
        {
            SqlIndexTerm term = terms[position];
            int order = CompareValues(term.Collation, left[position], right[position], textEncoding);
            if (order != 0)
            {
                return term.IsDescending ? -order : order;
            }
        }

        return 0;
    }

    private static int CompareValues(SqlCollation collation, SqlValue left, SqlValue right, Encoding textEncoding)
    {
        bool comparesEncodedText = collation == SqlCollations.Binary
            && left.StorageClass == SqlStorageClass.Text
            && right.StorageClass == SqlStorageClass.Text;
        return comparesEncodedText
            ? Math.Sign(textEncoding.GetBytes(left.Text).AsSpan().SequenceCompareTo(textEncoding.GetBytes(right.Text)))
            : new SqlValueComparer(collation).Compare(left, right);
    }
}

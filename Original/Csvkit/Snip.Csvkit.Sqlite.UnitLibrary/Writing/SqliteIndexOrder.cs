using System.Text;
using Snip.Csvkit.Sql.Execution.Statements;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sqlite.Writing;

/// <summary>
/// An index's entries in the order its b-tree must hold them in a file of a given text encoding. BINARY compares text's
/// bytes in the file's encoding, so a UTF-16 file's order is not the UTF-8 one a session keeps; NOCASE and RTRIM compare
/// UTF-8 in every file (observed).
/// </summary>
internal static class SqliteIndexOrder
{
    /// <summary>The index's entries in the file's order.</summary>
    internal static IReadOnlyList<SqlIndexEntry> EntriesOf(SqlSchemaIndex index, Encoding textEncoding)
    {
        if (textEncoding is UTF8Encoding)
        {
            return index.Entries;
        }

        // The entries come with equal keys in rowid order and OrderBy is stable, so equal keys stay in it.
        IReadOnlyList<SqlIndexTerm> terms = index.Terms;
        return [.. index.Entries.OrderBy(entry => entry.Key, Comparer<IReadOnlyList<SqlValue>>.Create((left, right) => Compare(terms, left, right, textEncoding)))];
    }

    private static int Compare(IReadOnlyList<SqlIndexTerm> terms, IReadOnlyList<SqlValue> left, IReadOnlyList<SqlValue> right, Encoding textEncoding)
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

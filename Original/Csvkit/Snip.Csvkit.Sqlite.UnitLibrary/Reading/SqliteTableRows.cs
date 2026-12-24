using System.Text;
using Snip.Csvkit.Sql.Execution.Statements;
using Snip.Csvkit.Sql.Storage;
using Snip.Csvkit.Sqlite.Writing;

namespace Snip.Csvkit.Sqlite.Reading;

/// <summary>Reads and decodes the rows of the file's tables.</summary>
internal sealed class SqliteTableRows(SqlitePages pages, Encoding textEncoding)
{
    /// <summary>The rows of the rowid table with this root page, in rowid order.</summary>
    /// <exception cref="Sql.SqlException">The b-tree or a record is malformed.</exception>
    internal IEnumerable<SqliteTableRow> Read(long rootPage) =>
        SqliteTableTree.ReadRows(pages, rootPage).Select(row => new SqliteTableRow(row.RowId, SqliteRecord.Decode(row.Payload, textEncoding)));

    /// <summary>
    /// The rows of the WITHOUT ROWID table with this root page, in its PRIMARY KEY's order, numbered from 1. Each record's values
    /// begin with the key's (<c>fileformat2.html</c> 2.4).
    /// </summary>
    /// <param name="rootPage">The table's root page.</param>
    /// <param name="keyTerms">The key's terms.</param>
    /// <exception cref="Sql.SqlException">The b-tree or a record is malformed, a record is shorter than the key, or the keys do not increase.</exception>
    internal IEnumerable<SqliteTableRow> Read(long rootPage, IReadOnlyList<SqlIndexTerm> keyTerms)
    {
        long number = 0;
        SqlValue[]? previous = null;
        foreach (byte[] record in SqliteIndexTree.ReadRecords(pages, rootPage))
        {
            SqlValue[] values = SqliteRecord.Decode(record, textEncoding);
            if (values.Length < keyTerms.Count || (previous is not null && SqliteIndexOrder.Compare(keyTerms, previous, values, textEncoding) >= 0))
            {
                throw SqliteErrors.Malformed();
            }

            previous = values;
            yield return new SqliteTableRow(++number, values);
        }
    }

    /// <summary>
    /// Walks an index's b-tree, whose records are not used, so that no page of it can be another structure's too.
    /// </summary>
    /// <exception cref="Sql.SqlException">The b-tree is malformed, or shares a page with what was read before.</exception>
    internal void ClaimIndex(long rootPage) => SqliteIndexTree.ReadRecords(pages, rootPage).Count();
}

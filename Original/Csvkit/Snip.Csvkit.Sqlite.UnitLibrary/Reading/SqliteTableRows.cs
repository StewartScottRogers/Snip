using System.Text;

namespace Snip.Csvkit.Sqlite.Reading;

/// <summary>Reads and decodes the rows of the file's table b-trees.</summary>
internal sealed class SqliteTableRows(SqlitePages pages, Encoding textEncoding)
{
    /// <summary>The rows of the table with this root page, in rowid order.</summary>
    /// <exception cref="Sql.SqlException">The b-tree or a record is malformed.</exception>
    internal IEnumerable<SqliteTableRow> Read(long rootPage) =>
        SqliteTableTree.ReadRows(pages, rootPage).Select(row => new SqliteTableRow(row.RowId, SqliteRecord.Decode(row.Payload, textEncoding)));
}

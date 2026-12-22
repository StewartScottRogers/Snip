using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Sql.Session;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sqlite.Connections;

/// <summary>
/// The rows csvsql and sql2csv print (csvkit 2.2.0 <c>csvsql.py</c> lines 261-265, <c>sql2csv.py</c> lines 84-91):
/// <c>agate.csv.writer</c> given the values as Python's <c>sqlite3</c> returns them.
/// </summary>
public static class SqlResultCsv
{
    /// <summary>Writes the result, or nothing when the statement was one that returns no rows.</summary>
    /// <param name="result">The result.</param>
    /// <param name="output">Where the CSV goes.</param>
    /// <param name="lineNumbers">Whether <c>-l</c> puts a line number column first.</param>
    /// <param name="header">Whether the column names are written first.</param>
    public static void Write(SqlResult result, TextWriter output, bool lineNumbers, bool header)
    {
        ArgumentNullException.ThrowIfNull(result);
        if (!result.ReturnsRows)
        {
            return;
        }

        AgateCsvWriter writer = new(output, new CsvDialectOptions(), lineNumbers);
        if (header)
        {
            writer.WriteRow(result.ColumnNames);
        }

        writer.WriteRows(result.Rows.Select(row => row.Select(PythonValueOf)));
    }

    /// <summary>None, an <c>int</c>, a <c>float</c>, a <c>str</c>, or the text of a <c>bytes</c>.</summary>
    private static object? PythonValueOf(SqlValue value) => value.StorageClass switch
    {
        SqlStorageClass.Null => null,
        SqlStorageClass.Integer => value.Integer,
        SqlStorageClass.Real => value.Real,
        SqlStorageClass.Text => value.Text,
        _ => PythonBytes.Repr(value.Blob.Span),
    };
}

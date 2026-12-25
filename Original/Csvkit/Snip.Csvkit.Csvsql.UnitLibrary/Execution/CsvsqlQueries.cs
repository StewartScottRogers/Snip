using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Arguments.Input;
using Snip.Csvkit.Sql.Session;
using Snip.Csvkit.Sqlite.Connections;

namespace Snip.Csvkit.Csvsql.Execution;

/// <summary>csvsql's <c>--query</c> (csvkit 2.2.0 <c>csvsql.py</c> lines 245-265).</summary>
internal static class CsvsqlQueries
{
    /// <summary>
    /// Runs every statement of every <c>--query</c>, and prints the last one's rows with a header. Every file is read, and
    /// every text split, before any statement runs.
    /// </summary>
    /// <param name="run">What the run reads and writes.</param>
    /// <param name="connection">The connection.</param>
    /// <param name="queries">The <c>--query</c> values, each SQL or a file's name.</param>
    /// <exception cref="PythonException">A statement's error, the <c>OSError</c> of a query file that cannot be read, or <c>AttributeError</c> when every one is blank (line 261, on None).</exception>
    internal static void Run(CsvsqlConnectionRun run, DatabaseConnection connection, IReadOnlyList<string> queries)
    {
        string[] statements = [.. queries.SelectMany(query => Split(TextOf(query, run.Environment.OpenFile), run.Options.SqlDelimiter))];
        SqlResult? last = null;
        foreach (string statement in statements.Where(statement => !statement.All(PythonStrings.IsSpace)))
        {
            last = connection.Execute(statement);
        }

        if (last is null)
        {
            throw new PythonException("AttributeError", "'NoneType' object has no attribute 'returns_rows'");
        }

        SqlResultCsv.Write(last, run.StandardOutput, run.LineNumbers, header: true);
    }

    /// <summary>Python's <c>text.split(delimiter)</c>.</summary>
    /// <param name="text">The text.</param>
    /// <param name="delimiter">The <c>--sql-delimiter</c>.</param>
    /// <returns>The pieces.</returns>
    /// <exception cref="PythonException"><c>ValueError</c> for an empty delimiter (CPython 3.14 <c>Objects/stringlib/split.h</c>).</exception>
    internal static string[] Split(string text, string delimiter) =>
        delimiter.Length == 0 ? throw new PythonException("ValueError", "empty separator") : text.Split(delimiter);

    /// <summary>
    /// Lines 248-250: the text of the file the query names, <c>open(query).read()</c>, or the query itself when
    /// <c>os.path.exists</c> finds none. A file that exists but cannot be opened is an error, never SQL (ADR-0300).
    /// Read as UTF-8 on every platform, as csvgrep's <c>-f</c> is (ADR-0120).
    /// </summary>
    private static string TextOf(string query, Func<string, Stream> openFile)
    {
        byte[] bytes;
        try
        {
            using Stream file = openFile(query);
            using MemoryStream buffer = new();
            file.CopyTo(buffer);
            bytes = buffer.ToArray();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
        {
            // On Windows a link to a missing file exists to .NET but not to os.path.exists; opening it finds no file.
            if (error is FileNotFoundException || !PythonPathExistence.Exists(query))
            {
                return query;
            }

            throw PythonOpenError.From(error, query);
        }

        return PythonCodecs.Decode(bytes, "utf-8").Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
    }
}

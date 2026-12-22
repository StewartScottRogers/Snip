using System.Text;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Arguments.Common;
using Snip.Csvkit.Arguments.Input;
using Snip.Csvkit.Arguments.Parsing;
using Snip.Csvkit.Sql;
using Snip.Csvkit.Sqlite.Connections;
using Snip.Csvkit.Sqlite.Writing;

namespace Snip.Csvkit.Sql2csv;

/// <summary>
/// csvkit 2.2.0's sql2csv (<c>csvkit/utilities/sql2csv.py</c>, run through <c>CSVKitUtility.run</c>): runs one SQL
/// statement, from <c>--query</c>, <c>FILE</c> or standard input, on the sqlite database <c>--db</c> names, and writes its
/// rows as CSV. It never commits, so an INSERT, UPDATE or DELETE is undone, while a CREATE or DROP stays (ADR-0179).
/// </summary>
public static class Sql2csvTool
{
    /// <summary>Runs sql2csv in the running process's surroundings.</summary>
    /// <param name="arguments">The arguments after the tool's name.</param>
    /// <param name="standardInput">Standard input.</param>
    /// <param name="standardOutput">Standard output.</param>
    /// <param name="standardError">Standard error.</param>
    /// <returns>The exit code: 0, 1 when an exception ended the run, 2 for an argument error.</returns>
    public static int Run(IReadOnlyList<string> arguments, TextReader standardInput, TextWriter standardOutput, TextWriter standardError) =>
        Run(arguments, standardInput, standardOutput, standardError, CsvkitToolEnvironment.FromProcess());

    /// <summary>Runs sql2csv on the real disk's database files.</summary>
    /// <param name="arguments">The arguments after the tool's name.</param>
    /// <param name="standardInput">Standard input.</param>
    /// <param name="standardOutput">Standard output.</param>
    /// <param name="standardError">Standard error.</param>
    /// <param name="environment">The tool's surroundings.</param>
    /// <returns>The exit code: 0, 1 when an exception ended the run, 2 for an argument error.</returns>
    public static int Run(IReadOnlyList<string> arguments, TextReader standardInput, TextWriter standardOutput, TextWriter standardError, CsvkitToolEnvironment environment) =>
        Run(arguments, standardInput, standardOutput, standardError, environment, new DiskSqliteFileStore());

    /// <summary>Runs sql2csv with the database files <c>--db</c> names in a store.</summary>
    /// <param name="arguments">The arguments after the tool's name.</param>
    /// <param name="standardInput">Standard input.</param>
    /// <param name="standardOutput">Standard output.</param>
    /// <param name="standardError">Standard error.</param>
    /// <param name="environment">The tool's surroundings.</param>
    /// <param name="databaseFiles">The file system of the database files.</param>
    /// <returns>The exit code: 0, 1 when an exception ended the run, 2 for an argument error.</returns>
    public static int Run(IReadOnlyList<string> arguments, TextReader standardInput, TextWriter standardOutput, TextWriter standardError, CsvkitToolEnvironment environment, ISqliteFileStore databaseFiles)
    {
        ArgumentNullException.ThrowIfNull(standardInput);
        ArgumentNullException.ThrowIfNull(standardOutput);
        ArgumentNullException.ThrowIfNull(standardError);
        ArgumentNullException.ThrowIfNull(environment);
        Sql2csvStreams streams = new(standardInput, standardOutput, standardError);
        ArgumentParser parser = Sql2csvArguments.CreateParser();
        ArgumentParseOutcome outcome = parser.Parse(arguments, environment.ParserConsole);
        if (outcome.Values is null)
        {
            return WriteOutcome(outcome, streams);
        }

        CommonArguments values = new(outcome.Values);
        try
        {
            return Main(parser, values, streams, environment, databaseFiles);
        }
        catch (Exception error) when (error is PythonException or DecoderFallbackException)
        {
            return CsvkitExceptionHandler.Report(error, CommonArguments.IsTrue(values.GetAttribute("verbose")), EncodingOf(values), streams.Error);
        }
    }

    private static int WriteOutcome(ArgumentParseOutcome outcome, Sql2csvStreams streams)
    {
        streams.Output.Write(outcome.StandardOutput);
        streams.Error.Write(outcome.StandardError);
        return outcome.ExitCode;
    }

    /// <summary><c>main</c> (sql2csv.py lines 54-94): connect first, then read the query, then run it.</summary>
    private static int Main(ArgumentParser parser, CommonArguments values, Sql2csvStreams streams, CsvkitToolEnvironment environment, ISqliteFileStore databaseFiles)
    {
        if (values.AdditionalInputExpected(environment.StandardInputIsTerminal) && !CommonArguments.IsTrue(values.GetAttribute("query")))
        {
            return WriteOutcome(parser.Error(Sql2csvArguments.NoInputError, environment.ParserConsole), streams);
        }

        DatabaseConnection connection = Connect(values, streams, environment, databaseFiles);
        connection.UseThenClose(() => WriteQueryResult(connection, values, streams, environment), streams.Error);
        return 0;
    }

    /// <summary>Lines 58-69. A file that is no database is reported with the query, the first statement SQLite would run on it.</summary>
    private static DatabaseConnection Connect(CommonArguments values, Sql2csvStreams streams, CsvkitToolEnvironment environment, ISqliteFileStore databaseFiles)
    {
        try
        {
            return DatabaseConnection.Open((string)values.GetAttribute("connection_string")!, PairsOf(values, "engine_option"), TimeProvider.System, databaseFiles);
        }
        catch (SqlException error)
        {
            throw DatabaseErrors.OfUnreadableDatabase(error, ReadQuery(values, streams, environment));
        }
    }

    /// <summary>Lines 71-91.</summary>
    private static void WriteQueryResult(DatabaseConnection connection, CommonArguments values, Sql2csvStreams streams, CsvkitToolEnvironment environment)
    {
        string query = ReadQuery(values, streams, environment);
        DatabaseConnection.RequireExecutionOptions(PairsOf(values, "execution_option"));
        SqlResultCsv.Write(connection.Execute(query), streams.Output, values.ExtractCsvWriterLineNumbers(), !CommonArguments.IsTrue(values.GetAttribute("no_header_row")));
    }

    /// <summary>Lines 71-81: <c>--query</c> stripped, unless it is empty; else the whole of <c>FILE</c> or standard input as it is.</summary>
    private static string ReadQuery(CommonArguments values, Sql2csvStreams streams, CsvkitToolEnvironment environment)
    {
        if (values.GetAttribute("query") is string { Length: > 0 } query)
        {
            return Strip(query);
        }

        string encoding = EncodingOf(values);
        CsvkitInputFile file = CsvkitInputFile.Open(values.GetAttribute("input_path") as string, encoding, streams.Input, environment.OpenFile);
        if (file.IsStandardInput)
        {
            // sys.stdin.reconfigure looks the codec up (cli.py line 276).
            PythonCodecs.Decode([], encoding);
        }

        return string.Concat(file.Lines);
    }

    /// <summary>Python's <c>str.strip()</c>.</summary>
    private static string Strip(string text)
    {
        int start = 0;
        int end = text.Length;
        while (start < end && PythonStrings.IsSpace(text[start]))
        {
            start++;
        }

        while (end > start && PythonStrings.IsSpace(text[end - 1]))
        {
            end--;
        }

        return text[start..end];
    }

    private static string EncodingOf(CommonArguments values) => (string)values.GetAttribute("encoding")!;

    private static IEnumerable<KeyValuePair<string, string>> PairsOf(CommonArguments values, string name) =>
        ((List<object?>)values.GetAttribute(name)!).Cast<List<object?>>().Select(pair => KeyValuePair.Create((string)pair[0]!, (string)pair[1]!));
}

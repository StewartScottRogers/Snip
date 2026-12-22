using System.Numerics;
using System.Text;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agatesql.Naming;
using Snip.Csvkit.Agatesql.Tables;
using Snip.Csvkit.Arguments.Common;
using Snip.Csvkit.Arguments.Input;
using Snip.Csvkit.Arguments.Parsing;
using Snip.Csvkit.Csvsql.Execution;
using Snip.Csvkit.Sqlite.Writing;

namespace Snip.Csvkit.Csvsql;

/// <summary>
/// csvkit 2.2.0's csvsql (<c>csvkit/utilities/csvsql.py</c>, run through <c>CSVKitUtility.run</c>): parses csvsql's
/// options, makes <c>main</c>'s checks, opens every file and, with no connection (no <c>--db</c> and no
/// <c>--query</c>), prints agate-sql's <c>CREATE TABLE</c> for each input that has rows, in <c>--dialect</c>.
/// With a connection it hands the run to an <see cref="IConnectionRunner"/>.
/// </summary>
public static class CsvsqlTool
{
    /// <summary>Runs csvsql in the running process's surroundings.</summary>
    /// <param name="arguments">The arguments after the tool's name.</param>
    /// <param name="standardInput">Standard input.</param>
    /// <param name="standardOutput">Standard output.</param>
    /// <param name="standardError">Standard error.</param>
    /// <returns>The exit code: 0, 1 when an exception ended the run, 2 for an argument error.</returns>
    public static int Run(IReadOnlyList<string> arguments, TextReader standardInput, TextWriter standardOutput, TextWriter standardError) =>
        Run(arguments, standardInput, standardOutput, standardError, CsvkitToolEnvironment.FromProcess());

    /// <summary>Runs csvsql.</summary>
    /// <param name="arguments">The arguments after the tool's name.</param>
    /// <param name="standardInput">Standard input.</param>
    /// <param name="standardOutput">Standard output.</param>
    /// <param name="standardError">Standard error.</param>
    /// <param name="environment">The tool's surroundings.</param>
    /// <returns>The exit code: 0, 1 when an exception ended the run, 2 for an argument error.</returns>
    public static int Run(IReadOnlyList<string> arguments, TextReader standardInput, TextWriter standardOutput, TextWriter standardError, CsvkitToolEnvironment environment) =>
        Run(arguments, new CsvsqlStreams(standardInput, standardOutput, standardError), environment, CsvsqlConnectionRunners.Default, TimeProvider.System);

    /// <summary>Runs csvsql with the database files <c>--db</c> names in a store.</summary>
    /// <param name="arguments">The arguments after the tool's name.</param>
    /// <param name="standardInput">Standard input.</param>
    /// <param name="standardOutput">Standard output.</param>
    /// <param name="standardError">Standard error.</param>
    /// <param name="environment">The tool's surroundings.</param>
    /// <param name="databaseFiles">The file system of the database files.</param>
    /// <returns>The exit code: 0, 1 when an exception ended the run, 2 for an argument error.</returns>
    public static int Run(IReadOnlyList<string> arguments, TextReader standardInput, TextWriter standardOutput, TextWriter standardError, CsvkitToolEnvironment environment, ISqliteFileStore databaseFiles) =>
        Run(arguments, new CsvsqlStreams(standardInput, standardOutput, standardError), environment, new DatabaseConnectionRunner(TimeProvider.System, databaseFiles), TimeProvider.System);

    /// <summary>Runs csvsql with the given connection runner and the clock type inference reads today's date from.</summary>
    internal static int Run(IReadOnlyList<string> arguments, CsvsqlStreams streams, CsvkitToolEnvironment environment, IConnectionRunner connectionRunner, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(streams.Input);
        ArgumentNullException.ThrowIfNull(streams.Output);
        ArgumentNullException.ThrowIfNull(streams.Error);
        ArgumentNullException.ThrowIfNull(environment);
        ArgumentParser parser = CsvsqlArguments.CreateParser(environment.ReadEnvironmentVariable);
        ArgumentParseOutcome outcome = parser.Parse(arguments, environment.ParserConsole);
        if (outcome.Values is null)
        {
            return WriteOutcome(outcome, streams);
        }

        CommonArguments values = new(outcome.Values);
        string encoding = (string)values.GetAttribute("encoding")!;
        try
        {
            return Main(parser, values, streams, environment, connectionRunner, timeProvider);
        }
        catch (Exception error) when (error is PythonException or DecoderFallbackException or AgateFieldSizeLimitException or NotSupportedException)
        {
            return CsvkitExceptionHandler.Report(error, CommonArguments.IsTrue(values.GetAttribute("verbose")), encoding, streams.Error);
        }
    }

    private static int WriteOutcome(ArgumentParseOutcome outcome, CsvsqlStreams streams)
    {
        streams.Output.Write(outcome.StandardOutput);
        streams.Error.Write(outcome.StandardError);
        return outcome.ExitCode;
    }

    /// <summary><c>run</c> (cli.py lines 130-149) and <c>main</c> (csvsql.py lines 100-169).</summary>
    private static int Main(ArgumentParser parser, CommonArguments values, CsvsqlStreams streams, CsvkitToolEnvironment environment, IConnectionRunner connectionRunner, TimeProvider timeProvider)
    {
        CsvReaderArguments readerArguments = values.ExtractCsvReaderArguments();
        WriteByteOrderMarkWhenAsked(values, streams.Output);
        CsvsqlOptions options = CsvsqlOptions.From(values);
        string? argumentError = FindArgumentError(options, environment.StandardInputIsTerminal);
        if (argumentError is not null)
        {
            return WriteOutcome(parser.Error(argumentError, environment.ParserConsole), streams);
        }

        List<CsvsqlInput> inputs = CsvsqlInputs.Open(options.InputPaths, (string)values.GetAttribute("encoding")!, streams.Input, environment.OpenFile);
        CsvsqlTableNames tableNames = CsvsqlTableNames.ForThisPlatform(options.TableNames);
        CsvsqlTableReader tableReader = new(options, readerArguments, (BigInteger)values.GetAttribute("skip_lines")!, streams.Error, timeProvider);
        if (options.ConnectionString is not null)
        {
            return connectionRunner.Run(new CsvsqlConnectionRun(options, inputs, tableNames, tableReader, values.ExtractCsvWriterLineNumbers(), streams.Output, streams.Error, environment));
        }

        foreach (CsvsqlInput input in inputs)
        {
            WriteCreateTable(options, tableNames.Next(input.Path), tableReader.Read(input), streams.Output);
        }

        return 0;
    }

    /// <summary><c>run</c>'s byte order mark (cli.py lines 138-139), written before <c>main</c>.</summary>
    private static void WriteByteOrderMarkWhenAsked(CommonArguments values, TextWriter standardOutput)
    {
        if (CommonArguments.IsTrue(values.GetAttribute("add_bom")))
        {
            standardOutput.Write('\uFEFF');
        }
    }

    /// <summary>csvsql.py lines 101-102 (a terminal and no file), then <see cref="CsvsqlArguments.FindArgumentError"/>.</summary>
    private static string? FindArgumentError(CsvsqlOptions options, bool standardInputIsTerminal) =>
        standardInputIsTerminal && options.InputPaths.SequenceEqual(["-"])
            ? CsvsqlArguments.NoInputError
            : CsvsqlArguments.FindArgumentError(options);

    /// <summary>
    /// csvsql.py lines 206 and 232-242: a table with rows (agate's <c>Table.__len__</c> makes an empty one false) prints
    /// <c>to_sql_create_statement</c> and a newline. <c>from_csv</c> catches the <c>StopIteration</c> of an empty
    /// input itself (agate <c>table/from_csv.py</c> lines 89-92), so csvsql's own <c>except StopIteration</c> is not reached.
    /// </summary>
    private static void WriteCreateTable(CsvsqlOptions options, string tableName, AgateTable table, TextWriter standardOutput)
    {
        if (table.Rows.Count == 0)
        {
            return;
        }

        AgateSqlTableOptions tableOptions = new(tableName)
        {
            Dialect = options.Dialect,
            DbSchema = options.DbSchema,
            Constraints = !options.NoConstraints,
            UniqueConstraint = options.UniqueConstraint,
        };
        standardOutput.Write(AgateSqlCreateStatement.Create(table, tableOptions) + "\n");
    }
}

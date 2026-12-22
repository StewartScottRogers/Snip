using Snip.Csvkit.Arguments.Common;
using Snip.Csvkit.Arguments.Parsing;

namespace Snip.Csvkit.Sql2csv;

/// <summary>
/// sql2csv's parser (<c>csvkit/utilities/sql2csv.py</c> lines 8-52 at tag 2.2.0): of the common options only <c>-v</c>,
/// <c>-l</c> and <c>-V</c>, then sql2csv's own, whose <c>-e</c> and <c>-H</c> are not the common ones.
/// </summary>
public static class Sql2csvArguments
{
    /// <summary>The tool's <c>description</c> (line 9).</summary>
    public const string Description = "Execute a SQL query on a database and output the result to a CSV file.";

    /// <summary>The <c>argparser.error</c> message when standard input is a terminal and there is no query (lines 55-56).</summary>
    public const string NoInputError = "You must provide an input file or piped data.";

    /// <summary>The <c>--db</c> default (line 15): a new database in memory.</summary>
    public const string DefaultConnectionString = "sqlite://";

    /// <summary>The <c>--encoding</c> default (line 36); <c>PYTHONIOENCODING</c> is not read.</summary>
    public const string DefaultEncoding = "utf-8";

    private static readonly string[] OverrideFlags = ["f", "b", "d", "e", "H", "I", "K", "L", "p", "q", "S", "t", "u", "z", "zero", "add-bom"];

    /// <summary>Creates sql2csv's parser, as <c>CSVKitUtility.__init__</c> and <c>add_arguments</c> build it.</summary>
    /// <returns>The parser.</returns>
    public static ArgumentParser CreateParser()
    {
        ArgumentParser parser = CommonOptions.CreateParser("sql2csv", Description, string.Empty, OverrideFlags, _ => null);
        foreach (Argument argument in OwnArguments())
        {
            parser.AddArgument(argument);
        }

        return parser;
    }

    // --execution-option starts from no_parameters and stream_results in csvkit, neither of which changes anything on sqlite.
    private static Argument[] OwnArguments() =>
    [
        new() { OptionStrings = ["--db"], Dest = "connection_string", Default = DefaultConnectionString, Help = "A SQLAlchemy connection string to connect to a database." },
        new() { OptionStrings = ["--engine-option"], Dest = "engine_option", Nargs = ArgumentNargs.Exactly(2), Action = ArgumentAction.Append, Default = new List<object?>(), Help = "A keyword argument to SQLAlchemy's create_engine(), as a space-separated pair. This option can be specified multiple times. For example: thick_mode True" },
        new() { OptionStrings = ["--execution-option"], Dest = "execution_option", Nargs = ArgumentNargs.Exactly(2), Action = ArgumentAction.Append, Default = new List<object?>(), Help = "A keyword argument to SQLAlchemy's execution_options(), as a space-separated pair. This option can be specified multiple times. For example: stream_results True" },
        new() { Metavar = "FILE", Nargs = ArgumentNargs.Optional, Dest = "input_path", Help = "The file to use as SQL query. If FILE and --query are omitted, the query is piped data via STDIN." },
        new() { OptionStrings = ["--query"], Help = "The SQL query to execute. Overrides FILE and STDIN." },
        new() { OptionStrings = ["-e", "--encoding"], Dest = "encoding", Default = DefaultEncoding, Help = "Specify the encoding of the input query file." },
        new() { OptionStrings = ["-H", "--no-header-row"], Dest = "no_header_row", Action = ArgumentAction.StoreTrue, Help = "Do not output column names." },
    ];
}

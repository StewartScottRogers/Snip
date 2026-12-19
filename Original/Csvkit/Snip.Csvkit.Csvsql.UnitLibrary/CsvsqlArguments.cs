using System.Numerics;
using Snip.Csvkit.Arguments.Common;
using Snip.Csvkit.Arguments.Parsing;

namespace Snip.Csvkit.Csvsql;

/// <summary>
/// csvsql's parser (<c>csvkit/utilities/csvsql.py</c> lines 19-98 at tag 2.2.0): every common option but the single
/// <c>FILE</c> (<c>override_flags = ['f']</c>), then <c>FILE ...</c> and csvsql's own options; and the
/// <c>argparser.error</c> checks its <c>main</c> makes (lines 101-140).
/// </summary>
public static class CsvsqlArguments
{
    /// <summary>The tool's <c>description</c> (csvsql.py lines 20-21).</summary>
    public const string Description = "Generate SQL statements for one or more CSV files, or execute those statements directly on a database, and execute one or more SQL queries.";

    /// <summary>The <c>argparser.error</c> message when standard input is a terminal and no file is given (csvsql.py lines 101-102).</summary>
    public const string NoInputError = "You must provide an input file or piped data.";

    /// <summary>The connection <c>--query</c> without <c>--db</c> uses (csvsql.py lines 115-117).</summary>
    public const string InMemoryConnectionString = "sqlite:///:memory:";

    private static readonly string[] OverrideFlags = ["f"];

    /// <summary>
    /// <c>DIALECTS</c> (csvsql.py line 16): SQLAlchemy 2.1.10's <c>dialects.__all__</c>
    /// (<c>lib/sqlalchemy/dialects/__init__.py</c> line 21), with no third-party dialect entry point installed.
    /// </summary>
    public static IReadOnlyList<object> Dialects { get; } = ["mssql", "mysql", "oracle", "postgresql", "sqlite"];

    /// <summary>Creates csvsql's parser, as <c>CSVKitUtility.__init__</c> and <c>add_arguments</c> build it.</summary>
    /// <param name="readEnvironmentVariable">Returns an environment variable's value, or <see langword="null"/>; read for <c>PYTHONIOENCODING</c>.</param>
    /// <returns>The parser.</returns>
    public static ArgumentParser CreateParser(Func<string, string?> readEnvironmentVariable)
    {
        ArgumentParser parser = CommonOptions.CreateParser("csvsql", Description, string.Empty, OverrideFlags, readEnvironmentVariable);
        foreach (Argument argument in OwnArguments())
        {
            parser.AddArgument(argument);
        }

        return parser;
    }

    /// <summary>
    /// <c>main</c>'s <c>argparser.error</c> checks after <c>--query</c> has set the connection (csvsql.py lines 119-140),
    /// in csvkit's order.
    /// </summary>
    /// <param name="options">The options, with the connection and <c>--insert</c> as lines 115-117 leave them.</param>
    /// <returns>The first error message, or <see langword="null"/> when the options pass.</returns>
    public static string? FindArgumentError(CsvsqlOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        bool connected = options.ConnectionString is not null;
        (bool Failed, string Message)[] checks =
        [
            (options.Dialect is not null & connected, "The --dialect option is only valid when neither --db nor --query are specified."),
            (options.Insert & !connected, "The --insert option is only valid when either --db or --query is specified."),
            .. InsertDependencyChecks(options),
        ];
        return checks.FirstOrDefault(check => check.Failed).Message;
    }

    /// <summary>Lines 124-140: the options that need <c>--insert</c>, and the two that exclude <c>--no-create</c>.</summary>
    private static (bool Failed, string Message)[] InsertDependencyChecks(CsvsqlOptions options)
    {
        bool insert = options.Insert;
        return
        [
            (options.NoCreate & !insert, RequiresInsert("--no-create")),
            (options.CreateIfNotExists & !insert, RequiresInsert("--create-if-not-exists")),
            (options.Overwrite & !insert, RequiresInsert("--overwrite")),
            (options.Overwrite & options.NoCreate, "The --overwrite option is only valid if --no-create is not specified."),
            (CommonArguments.IsTrue(options.BeforeInsert) & !insert, RequiresInsert("--before-insert")),
            (CommonArguments.IsTrue(options.AfterInsert) & !insert, RequiresInsert("--after-insert")),
            (CommonArguments.IsTrue(options.ChunkSize) & !insert, RequiresInsert("--chunk-size")),
            (options.NoCreate & options.CreateIfNotExists, "The --no-create and --create-if-not-exists options are mutually exclusive."),
        ];
    }

    private static string RequiresInsert(string option) => $"The {option} option is only valid if --insert is also specified.";

    private static Argument[] OwnArguments() =>
    [
        new() { Metavar = "FILE", Nargs = ArgumentNargs.ZeroOrMore, Dest = "input_paths", Default = new List<object?> { "-" }, Help = "The CSV file(s) to operate on. If omitted, will accept input as piped data via STDIN." },
        new() { OptionStrings = ["-i", "--dialect"], Dest = "dialect", Choices = Dialects, Help = "Dialect of SQL to generate. Cannot be used with --db." },
        new() { OptionStrings = ["--db"], Dest = "connection_string", Help = "If present, a SQLAlchemy connection string to use to directly execute generated SQL on a database." },
        new() { OptionStrings = ["--engine-option"], Dest = "engine_option", Nargs = ArgumentNargs.Exactly(2), Action = ArgumentAction.Append, Default = new List<object?>(), Help = "A keyword argument to SQLAlchemy's create_engine(), as a space-separated pair. This option can be specified multiple times. For example: thick_mode True" },
        new() { OptionStrings = ["--query"], Dest = "queries", Action = ArgumentAction.Append, Help = "Execute one or more SQL queries delimited by --sql-delimiter, and output the result of the last query as CSV. QUERY may be a filename. --query may be specified multiple times." },
        new() { OptionStrings = ["--insert"], Dest = "insert", Action = ArgumentAction.StoreTrue, Help = "Insert the data into the table. Requires --db." },
        new() { OptionStrings = ["--prefix"], Action = ArgumentAction.Append, Default = new List<object?>(), Help = "Add an expression following the INSERT keyword, like OR IGNORE or OR REPLACE." },
        new() { OptionStrings = ["--before-insert"], Dest = "before_insert", Help = "Before the INSERT command, execute one or more SQL queries delimited by --sql-delimiter. Requires --insert." },
        new() { OptionStrings = ["--after-insert"], Dest = "after_insert", Help = "After the INSERT command, execute one or more SQL queries delimited by --sql-delimiter. Requires --insert." },
        new() { OptionStrings = ["--sql-delimiter"], Dest = "sql_delimiter", Default = ";", Help = "Delimiter separating SQL queries in --query, --before-insert, and --after-insert." },
        new() { OptionStrings = ["--tables"], Dest = "table_names", Help = "A comma-separated list of names of tables to be created. By default, the tables will be named after the filenames without extensions or \"stdin\"." },
        new() { OptionStrings = ["--no-constraints"], Dest = "no_constraints", Action = ArgumentAction.StoreTrue, Help = "Generate a schema without length limits or null checks. Useful when sampling big tables." },
        new() { OptionStrings = ["--unique-constraint"], Dest = "unique_constraint", Help = "A column-separated list of names of columns to include in a UNIQUE constraint." },
        new() { OptionStrings = ["--no-create"], Dest = "no_create", Action = ArgumentAction.StoreTrue, Help = "Skip creating the table. Requires --insert." },
        new() { OptionStrings = ["--create-if-not-exists"], Dest = "create_if_not_exists", Action = ArgumentAction.StoreTrue, Help = "Create the table if it does not exist, otherwise keep going. Requires --insert." },
        new() { OptionStrings = ["--overwrite"], Dest = "overwrite", Action = ArgumentAction.StoreTrue, Help = "Drop the table if it already exists. Requires --insert. Cannot be used with --no-create." },
        new() { OptionStrings = ["--db-schema"], Dest = "db_schema", Help = "Optional name of database schema to create table(s) in." },
        new() { OptionStrings = ["-y", "--snifflimit"], Dest = "sniff_limit", Type = ArgumentType.Int, Default = new BigInteger(1024), Help = "Limit CSV dialect sniffing to the specified number of bytes. Specify \"0\" to disable sniffing entirely, or \"-1\" to sniff the entire file." },
        new() { OptionStrings = ["-I", "--no-inference"], Dest = "no_inference", Action = ArgumentAction.StoreTrue, Help = "Disable type inference (and --locale, --date-format, --datetime-format, --no-leading-zeroes) when parsing the input." },
        new() { OptionStrings = ["--chunk-size"], Dest = "chunk_size", Type = ArgumentType.Int, Help = "Chunk size for batch insert into the table. Requires --insert." },
        new() { OptionStrings = ["--min-col-len"], Dest = "min_col_len", Type = ArgumentType.Int, Default = BigInteger.One, Help = "The minimum length of text columns." },
        new() { OptionStrings = ["--col-len-multiplier"], Dest = "col_len_multiplier", Type = ArgumentType.Int, Default = BigInteger.One, Help = "Multiply the maximum column length by this multiplier to accomodate larger values in later runs." },
    ];
}

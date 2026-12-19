using System.Numerics;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Arguments.Common;

namespace Snip.Csvkit.Csvsql;

/// <summary>
/// csvsql's own options as <c>main</c> reads them (<c>csvkit/utilities/csvsql.py</c> lines 100-140), after lines
/// 115-117: <c>--query</c> without <c>--db</c> connects to <see cref="CsvsqlArguments.InMemoryConnectionString"/> and
/// turns <c>--insert</c> on.
/// </summary>
public sealed record CsvsqlOptions
{
    /// <summary>Gets the <c>FILE ...</c> operands, or <c>-</c> alone when none were given.</summary>
    public required IReadOnlyList<string> InputPaths { get; init; }

    /// <summary>Gets the <c>-i</c>/<c>--dialect</c> name, or <see langword="null"/>.</summary>
    public string? Dialect { get; init; }

    /// <summary>
    /// Gets the connection string: <c>--db</c> when given and not empty, else <see cref="CsvsqlArguments.InMemoryConnectionString"/>
    /// when <c>--query</c> was given, else <see langword="null"/> (no connection: csvsql prints CREATE TABLE).
    /// </summary>
    public string? ConnectionString { get; init; }

    /// <summary>Gets the <c>--engine-option</c> pairs, in order.</summary>
    public IReadOnlyList<KeyValuePair<string, string>> EngineOptions { get; init; } = [];

    /// <summary>Gets the <c>--query</c> values in order, or <see langword="null"/> when none was given.</summary>
    public IReadOnlyList<string>? Queries { get; init; }

    /// <summary>Gets a value indicating whether rows are inserted: <c>--insert</c>, or <c>--query</c> without <c>--db</c>.</summary>
    public bool Insert { get; init; }

    /// <summary>Gets the <c>--prefix</c> expressions, in order.</summary>
    public IReadOnlyList<string> Prefixes { get; init; } = [];

    /// <summary>Gets the <c>--before-insert</c> statements, or <see langword="null"/>.</summary>
    public string? BeforeInsert { get; init; }

    /// <summary>Gets the <c>--after-insert</c> statements, or <see langword="null"/>.</summary>
    public string? AfterInsert { get; init; }

    /// <summary>Gets the <c>--sql-delimiter</c> (default <c>;</c>).</summary>
    public string SqlDelimiter { get; init; } = ";";

    /// <summary>Gets the <c>--tables</c> value, or <see langword="null"/>.</summary>
    public string? TableNames { get; init; }

    /// <summary>Gets a value indicating whether <c>--no-constraints</c> was given.</summary>
    public bool NoConstraints { get; init; }

    /// <summary>Gets the <c>--unique-constraint</c> column names split on commas (csvsql.py lines 111-112); empty when absent or empty.</summary>
    public IReadOnlyList<string> UniqueConstraint { get; init; } = [];

    /// <summary>Gets a value indicating whether <c>--no-create</c> was given.</summary>
    public bool NoCreate { get; init; }

    /// <summary>Gets a value indicating whether <c>--create-if-not-exists</c> was given.</summary>
    public bool CreateIfNotExists { get; init; }

    /// <summary>Gets a value indicating whether <c>--overwrite</c> was given.</summary>
    public bool Overwrite { get; init; }

    /// <summary>Gets the <c>--db-schema</c> value, or <see langword="null"/>.</summary>
    public string? DbSchema { get; init; }

    /// <summary>Gets the sniff limit <c>from_csv</c> is given (csvsql.py line 191): <see langword="null"/> (sniff everything) for <c>-y -1</c>.</summary>
    public BigInteger? SniffLimit { get; init; } = new BigInteger(1024);

    /// <summary>Gets the <c>--chunk-size</c> value, or <see langword="null"/>.</summary>
    public BigInteger? ChunkSize { get; init; }

    /// <summary>Gets the <c>--min-col-len</c> value (default 1).</summary>
    public BigInteger MinColLen { get; init; } = BigInteger.One;

    /// <summary>Gets the <c>--col-len-multiplier</c> value (default 1).</summary>
    public BigInteger ColLenMultiplier { get; init; } = BigInteger.One;

    /// <summary>Gets what <c>get_column_types</c> reads (<c>csvkit/cli.py</c> lines 352-389).</summary>
    public CsvkitTypeArguments TypeArguments { get; init; } = new();

    /// <summary>Reads the options from csvsql's parsed values.</summary>
    /// <param name="values">The values <see cref="CsvsqlArguments.CreateParser"/> parsed.</param>
    /// <returns>The options.</returns>
    public static CsvsqlOptions From(CommonArguments values)
    {
        ArgumentNullException.ThrowIfNull(values);
        string? database = values.GetAttribute("connection_string") as string;
        IReadOnlyList<string>? queries = QueriesOf(values);
        bool queryInMemory = queries is not null && string.IsNullOrEmpty(database);
        return WithTableOptions(values) with
        {
            ConnectionString = queryInMemory ? CsvsqlArguments.InMemoryConnectionString : NullWhenEmpty(database),
            EngineOptions = [.. ((List<object?>)values.GetAttribute("engine_option")!).Cast<List<object?>>().Select(pair => KeyValuePair.Create((string)pair[0]!, (string)pair[1]!))],
            Queries = queries,
            Insert = queryInMemory || IsSet(values, "insert"),
            Prefixes = Strings(values.GetAttribute("prefix")),
            BeforeInsert = values.GetAttribute("before_insert") as string,
            AfterInsert = values.GetAttribute("after_insert") as string,
            SqlDelimiter = (string)values.GetAttribute("sql_delimiter")!,
            ChunkSize = values.GetAttribute("chunk_size") as BigInteger?,
        };
    }

    /// <summary>The options that shape the tables and their statements.</summary>
    private static CsvsqlOptions WithTableOptions(CommonArguments values) => new()
    {
        InputPaths = Strings(values.GetAttribute("input_paths")),
        Dialect = values.GetAttribute("dialect") as string,
        TableNames = values.GetAttribute("table_names") as string,
        NoConstraints = IsSet(values, "no_constraints"),
        UniqueConstraint = UniqueConstraintOf(values),
        NoCreate = IsSet(values, "no_create"),
        CreateIfNotExists = IsSet(values, "create_if_not_exists"),
        Overwrite = IsSet(values, "overwrite"),
        DbSchema = values.GetAttribute("db_schema") as string,
        SniffLimit = SniffLimitOf((BigInteger)values.GetAttribute("sniff_limit")!),
        MinColLen = (BigInteger)values.GetAttribute("min_col_len")!,
        ColLenMultiplier = (BigInteger)values.GetAttribute("col_len_multiplier")!,
        TypeArguments = TypeArgumentsOf(values),
    };

    /// <summary>The <c>--query</c> values, or <see langword="null"/> (None) when none was given.</summary>
    private static List<string>? QueriesOf(CommonArguments values) =>
        values.GetAttribute("queries") is List<object?> given ? [.. given.Cast<string>()] : null;

    /// <summary>Lines 111-112: <c>--unique-constraint</c> split on commas when it is not empty.</summary>
    private static string[] UniqueConstraintOf(CommonArguments values) =>
        values.GetAttribute("unique_constraint") is string { Length: > 0 } unique ? unique.Split(',') : [];

    private static BigInteger? SniffLimitOf(BigInteger limit) => limit == BigInteger.MinusOne ? null : limit;

    private static string? NullWhenEmpty(string? text) => string.IsNullOrEmpty(text) ? null : text;

    private static List<string> Strings(object? value) => [.. ((IEnumerable<object?>)value!).Cast<string>()];

    private static bool IsSet(CommonArguments values, string name) => CommonArguments.IsTrue(values.GetAttribute(name));

    private static CsvkitTypeArguments TypeArgumentsOf(CommonArguments values) => new(
        Blanks: IsSet(values, "blanks"),
        NullValues: Strings(values.GetAttribute("null_values")),
        NoInference: IsSet(values, "no_inference"),
        Locale: (string)values.GetAttribute("locale")!,
        NoLeadingZeroes: IsSet(values, "no_leading_zeroes"),
        DateFormat: values.GetAttribute("date_format") as string,
        DatetimeFormat: values.GetAttribute("datetime_format") as string);
}

using System.Numerics;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Arguments.Common;
using Snip.Csvkit.Arguments.Input;
using Snip.Csvkit.Arguments.Parsing;

namespace Snip.Csvkit.Csvjoin;

/// <summary>
/// csvjoin's parser (<c>csvkit/utilities/csvjoin.py</c> lines 10-43 at tag 2.2.0): the common options less the
/// single <c>FILE</c>, then <c>FILE ...</c> (default <c>-</c>), <c>-c</c>, <c>--outer</c>, <c>--left</c>,
/// <c>--right</c>, <c>-y</c> and <c>-I</c>; and the <c>argparser.error</c> checks its <c>main</c> makes.
/// </summary>
public static class CsvjoinArguments
{
    /// <summary>The tool's <c>description</c> (csvjoin.py line 11).</summary>
    public const string Description = "Execute a SQL-like join to merge CSV files on a specified column or columns.";

    /// <summary>The tool's <c>epilog</c> (csvjoin.py line 12).</summary>
    public const string Epilog = "Note that the join operation requires reading all files into memory. Don't try this on very large files.";

    /// <summary>The <c>argparser.error</c> message when standard input is a terminal and no file is given (csvjoin.py lines 46-47).</summary>
    public const string NoInputError = "You must provide an input file or piped data.";

    /// <summary>The <c>argparser.error</c> message when <c>-c</c> names neither one column nor one per file (csvjoin.py lines 60-62).</summary>
    public const string ColumnCountError = "The number of join column names must match the number of files, or be a single column name that exists in all files.";

    /// <summary>The <c>argparser.error</c> message for an outer join without <c>-c</c> (csvjoin.py lines 64-65).</summary>
    public const string OuterJoinWithoutColumnsError = "You must provide join column names when performing an outer join.";

    /// <summary>The <c>argparser.error</c> message for <c>--left</c> with <c>--right</c> (csvjoin.py lines 67-68).</summary>
    public const string LeftAndRightError = "It is not valid to specify both a left and a right join.";

    private static readonly string[] OverrideFlags = ["f"];

    /// <summary>Creates csvjoin's parser, as <c>CSVKitUtility.__init__</c> and <c>add_arguments</c> build it.</summary>
    /// <param name="readEnvironmentVariable">Returns an environment variable's value, or <see langword="null"/>; read for <c>PYTHONIOENCODING</c>.</param>
    /// <returns>The parser.</returns>
    public static ArgumentParser CreateParser(Func<string, string?> readEnvironmentVariable)
    {
        ArgumentParser parser = CommonOptions.CreateParser("csvjoin", Description, Epilog, OverrideFlags, readEnvironmentVariable);
        parser.AddArgument(new Argument { Metavar = "FILE", Nargs = ArgumentNargs.ZeroOrMore, Dest = "input_paths", Default = new List<object?> { "-" }, Help = "The CSV files to operate on. If only one is specified, it will be copied to STDOUT." });
        parser.AddArgument(new Argument { OptionStrings = ["-c", "--columns"], Dest = "columns", Help = "The column name(s) on which to join. Should be either one name (or index) or a comma-separated list with one name (or index) per file, in the same order in which the files were specified. If not specified, the two files will be joined sequentially without matching." });
        parser.AddArgument(new Argument { OptionStrings = ["--outer"], Dest = "outer_join", Action = ArgumentAction.StoreTrue, Help = "Perform a full outer join, rather than the default inner join." });
        parser.AddArgument(new Argument { OptionStrings = ["--left"], Dest = "left_join", Action = ArgumentAction.StoreTrue, Help = "Perform a left outer join, rather than the default inner join. If more than two files are provided this will be executed as a sequence of left outer joins, starting at the left." });
        parser.AddArgument(new Argument { OptionStrings = ["--right"], Dest = "right_join", Action = ArgumentAction.StoreTrue, Help = "Perform a right outer join, rather than the default inner join. If more than two files are provided this will be executed as a sequence of right outer joins, starting at the right." });
        parser.AddArgument(new Argument { OptionStrings = ["-y", "--snifflimit"], Dest = "sniff_limit", Type = ArgumentType.Int, Default = new BigInteger(1024), Help = "Limit CSV dialect sniffing to the specified number of bytes. Specify \"0\" to disable sniffing entirely, or \"-1\" to sniff the entire file." });
        parser.AddArgument(new Argument { OptionStrings = ["-I", "--no-inference"], Dest = "no_inference", Action = ArgumentAction.StoreTrue, Help = "Disable type inference (and --locale, --date-format, --datetime-format, --no-leading-zeroes) when parsing the input." });
        return parser;
    }

    /// <summary>The <c>FILE ...</c> operands, or <c>['-']</c> when none were given.</summary>
    /// <param name="values">The parsed values.</param>
    /// <returns>The input paths.</returns>
    public static IReadOnlyList<string> InputPaths(CommonArguments values)
    {
        ArgumentNullException.ThrowIfNull(values);
        return [.. ((IEnumerable<object?>)values.GetAttribute("input_paths")!).Cast<string>()];
    }

    /// <summary>
    /// The join column names <c>-c</c> gives, split on commas and stripped (<c>_parse_join_column_names</c>,
    /// csvjoin.py lines 120-124), one repeated for every file (lines 57-58); <see langword="null"/> when <c>-c</c>
    /// is absent or empty.
    /// </summary>
    /// <param name="values">The parsed values.</param>
    /// <returns>The names, or <see langword="null"/>.</returns>
    public static IReadOnlyList<string>? JoinColumnNames(CommonArguments values)
    {
        ArgumentNullException.ThrowIfNull(values);
        if (values.GetAttribute("columns") is not string { Length: > 0 } columns)
        {
            return null;
        }

        string[] names = [.. columns.Split(',').Select(Strip)];
        return names.Length == 1 ? [.. Enumerable.Repeat(names[0], InputPaths(values).Count)] : names;
    }

    /// <summary>The join the options ask for (csvjoin.py lines 92-116): <c>--left</c> first, then <c>--right</c>, <c>--outer</c>, <c>-c</c>.</summary>
    /// <param name="values">The parsed values.</param>
    /// <returns>The join kind.</returns>
    public static CsvjoinKind Kind(CommonArguments values)
    {
        ArgumentNullException.ThrowIfNull(values);
        if (IsSet(values, "left_join"))
        {
            return CsvjoinKind.Left;
        }

        if (IsSet(values, "right_join"))
        {
            return CsvjoinKind.Right;
        }

        if (IsSet(values, "outer_join"))
        {
            return CsvjoinKind.Outer;
        }

        return JoinColumnNames(values) is null ? CsvjoinKind.Sequential : CsvjoinKind.Inner;
    }

    /// <summary>csvjoin's <c>argparser.error</c> checks after the files are opened (csvjoin.py lines 54-68), in order.</summary>
    /// <param name="values">The parsed values.</param>
    /// <returns>The first error message, or <see langword="null"/> when the arguments pass.</returns>
    public static string? FindArgumentError(CommonArguments values)
    {
        IReadOnlyList<string>? joinColumnNames = JoinColumnNames(values);
        if (joinColumnNames is null)
        {
            return IsOuterJoin(values) ? OuterJoinWithoutColumnsError : null;
        }

        if (joinColumnNames.Count != InputPaths(values).Count)
        {
            return ColumnCountError;
        }

        return IsLeftAndRightJoin(values) ? LeftAndRightError : null;
    }

    /// <summary>
    /// <c>sniff_limit</c> as <c>main</c> hands it to <c>from_csv</c> (csvjoin.py line 71): <see langword="null"/>
    /// (sniff everything) for <c>-1</c>, else the <c>-y</c> value.
    /// </summary>
    /// <param name="values">The parsed values.</param>
    /// <returns>The sniff limit, or <see langword="null"/>.</returns>
    public static BigInteger? SniffLimit(CommonArguments values)
    {
        ArgumentNullException.ThrowIfNull(values);
        BigInteger limit = (BigInteger)values.GetAttribute("sniff_limit")!;
        return limit == BigInteger.MinusOne ? null : limit;
    }

    /// <summary>The arguments <c>get_column_types</c> reads (cli.py lines 352-389).</summary>
    /// <param name="values">The parsed values.</param>
    /// <returns>The type arguments.</returns>
    public static CsvkitTypeArguments TypeArguments(CommonArguments values)
    {
        ArgumentNullException.ThrowIfNull(values);
        return new CsvkitTypeArguments(
            Blanks: IsSet(values, "blanks"),
            NullValues: [.. ((IEnumerable<object?>)values.GetAttribute("null_values")!).Cast<string>()],
            NoInference: IsSet(values, "no_inference"),
            Locale: (string)values.GetAttribute("locale")!,
            NoLeadingZeroes: IsSet(values, "no_leading_zeroes"),
            DateFormat: values.GetAttribute("date_format") as string,
            DatetimeFormat: values.GetAttribute("datetime_format") as string);
    }

    /// <summary>Python's <c>str.strip()</c>: the text without leading and trailing whitespace (<c>str.isspace</c>).</summary>
    private static string Strip(string text) => text.Trim([.. text.Where(PythonStrings.IsSpace).Distinct()]);

    private static bool IsOuterJoin(CommonArguments values) =>
        IsSet(values, "left_join") || IsSet(values, "right_join") || IsSet(values, "outer_join");

    private static bool IsLeftAndRightJoin(CommonArguments values) =>
        IsSet(values, "left_join") && IsSet(values, "right_join");

    private static bool IsSet(CommonArguments values, string name) => CommonArguments.IsTrue(values.GetAttribute(name));
}

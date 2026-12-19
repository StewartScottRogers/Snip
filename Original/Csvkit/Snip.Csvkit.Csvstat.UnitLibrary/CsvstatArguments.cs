using System.Numerics;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Arguments.Common;
using Snip.Csvkit.Arguments.Parsing;

namespace Snip.Csvkit.Csvstat;

/// <summary>
/// csvstat's parser (<c>csvkit/utilities/csvstat.py</c> lines 73-149 at tag 2.2.0): every common option, then
/// <c>--csv</c>, <c>--json</c>, <c>-i</c>, <c>-n</c>, <c>-c</c>, one flag per statistic, <c>--freq-count</c>,
/// <c>--count</c>, <c>--decimal-format</c>, <c>-G</c>, <c>-y</c> and <c>-I</c>; and what <c>main</c> reads from them.
/// </summary>
public static class CsvstatArguments
{
    /// <summary>The tool's <c>description</c> (csvstat.py line 71).</summary>
    public const string Description = "Print descriptive statistics for each column in a CSV file.";

    /// <summary>The <c>argparser.error</c> when standard input is a terminal and no file is given (csvstat.py lines 156-157).</summary>
    public const string NoInputError = "You must provide an input file or piped data.";

    /// <summary>The <c>argparser.error</c> for two statistic flags (csvstat.py lines 161-162).</summary>
    public const string OneOperationError = "Only one operation argument may be specified (--mean, --median, etc).";

    /// <summary>Creates csvstat's parser, as <c>CSVKitUtility.__init__</c> and <c>add_arguments</c> build it.</summary>
    /// <param name="readEnvironmentVariable">Returns an environment variable's value, or <see langword="null"/>; read for <c>PYTHONIOENCODING</c>.</param>
    /// <returns>The parser.</returns>
    public static ArgumentParser CreateParser(Func<string, string?> readEnvironmentVariable)
    {
        ArgumentParser parser = CommonOptions.CreateParser("csvstat", Description, string.Empty, [], readEnvironmentVariable);
        parser.AddArgument(Flag(["--csv"], "csv_output", "Output results as a CSV table, rather than plain text."));
        parser.AddArgument(Flag(["--json"], "json_output", "Output results as JSON text, rather than plain text."));
        parser.AddArgument(new Argument { OptionStrings = ["-i", "--indent"], Dest = "indent", Type = ArgumentType.Int, Help = "Indent the output JSON this many spaces. Disabled by default." });
        parser.AddArgument(Flag(["-n", "--names"], "names_only", "Display column names and indices from the input CSV and exit."));
        parser.AddArgument(new Argument { OptionStrings = ["-c", "--columns"], Dest = "columns", Help = "A comma-separated list of column indices, names or ranges to be examined, e.g. \"1,id,3-5\". Defaults to all columns." });
        parser.AddArgument(Flag(["--type"], "type_only", "Only output data type."));
        parser.AddArgument(Flag(["--nulls"], "nulls_only", "Only output whether columns contains nulls."));
        parser.AddArgument(Flag(["--non-nulls"], "nonnulls_only", "Only output counts of non-null values."));
        parser.AddArgument(Flag(["--unique"], "unique_only", "Only output counts of unique values."));
        parser.AddArgument(Flag(["--min"], "min_only", "Only output smallest values."));
        parser.AddArgument(Flag(["--max"], "max_only", "Only output largest values."));
        parser.AddArgument(Flag(["--sum"], "sum_only", "Only output sums."));
        parser.AddArgument(Flag(["--mean"], "mean_only", "Only output means."));
        parser.AddArgument(Flag(["--median"], "median_only", "Only output medians."));
        parser.AddArgument(Flag(["--stdev"], "stdev_only", "Only output standard deviations."));
        parser.AddArgument(Flag(["--len"], "len_only", "Only output the length of the longest values."));
        parser.AddArgument(Flag(["--max-precision"], "maxprecision_only", "Only output the most decimal places."));
        parser.AddArgument(Flag(["--freq"], "freq_only", "Only output lists of frequent values."));
        parser.AddArgument(new Argument { OptionStrings = ["--freq-count"], Dest = "freq_count", Type = ArgumentType.Int, Help = "The maximum number of frequent values to display." });
        parser.AddArgument(Flag(["--count"], "count_only", "Only output total row count."));
        parser.AddArgument(new Argument { OptionStrings = ["--decimal-format"], Dest = "decimal_format", Default = "%.3f", Help = "%%-format specification for printing decimal numbers. Defaults to locale-specific formatting with \"%%.3f\"." });
        parser.AddArgument(Flag(["-G", "--no-grouping-separator"], "no_grouping_separator", "Do not use grouping separators in decimal numbers."));
        parser.AddArgument(new Argument { OptionStrings = ["-y", "--snifflimit"], Dest = "sniff_limit", Type = ArgumentType.Int, Default = new BigInteger(1024), Help = "Limit CSV dialect sniffing to the specified number of bytes. Specify \"0\" to disable sniffing entirely, or \"-1\" to sniff the entire file." });
        parser.AddArgument(Flag(["-I", "--no-inference"], "no_inference", "Disable type inference (and --locale, --date-format, --datetime-format, --no-leading-zeroes) when parsing the input."));
        return parser;
    }

    /// <summary>
    /// <c>[op for op in OPERATIONS.keys() if getattr(self.args, op + '_only')]</c> (csvstat.py line 159): the statistics
    /// asked for alone, in <see cref="CsvstatOperations.All"/> order.
    /// </summary>
    /// <param name="values">The parsed values.</param>
    /// <returns>The operations.</returns>
    public static IReadOnlyList<CsvstatOperation> RequestedOperations(CommonArguments values)
    {
        ArgumentNullException.ThrowIfNull(values);
        return [.. CsvstatOperations.All.Where(operation => CommonArguments.IsTrue(values.GetAttribute(operation.Name + "_only")))];
    }

    /// <summary>
    /// The <c>freq_count</c> <c>get_freq</c> receives: the default 5 unless <c>--freq-count</c> is truthy (csvstat.py
    /// lines 201-202), so 0 counts as unset.
    /// </summary>
    /// <param name="values">The parsed values.</param>
    /// <returns>The count.</returns>
    public static BigInteger FrequencyCount(CommonArguments values)
    {
        ArgumentNullException.ThrowIfNull(values);
        return values.GetAttribute("freq_count") is BigInteger count && !count.IsZero ? count : 5;
    }

    /// <summary><c>self.args.sniff_limit if self.args.sniff_limit != -1 else None</c> (csvstat.py line 184).</summary>
    /// <param name="values">The parsed values.</param>
    /// <returns>The sniff limit, or <see langword="null"/> (None) to sniff the whole input.</returns>
    public static BigInteger? SniffLimit(CommonArguments values)
    {
        ArgumentNullException.ThrowIfNull(values);
        BigInteger limit = (BigInteger)values.GetAttribute("sniff_limit")!;
        return limit == BigInteger.MinusOne ? null : limit;
    }

    /// <summary>What <c>get_column_types</c> (<c>csvkit/cli.py</c> lines 352-389) reads from <c>self.args</c>.</summary>
    /// <param name="values">The parsed values.</param>
    /// <returns>The type arguments.</returns>
    public static CsvkitTypeArguments TypeArguments(CommonArguments values)
    {
        ArgumentNullException.ThrowIfNull(values);
        return new CsvkitTypeArguments(
            Blanks: CommonArguments.IsTrue(values.GetAttribute("blanks")),
            NullValues: [.. ((IEnumerable<object?>)values.GetAttribute("null_values")!).Cast<string>()],
            NoInference: CommonArguments.IsTrue(values.GetAttribute("no_inference")),
            Locale: (string)values.GetAttribute("locale")!,
            NoLeadingZeroes: CommonArguments.IsTrue(values.GetAttribute("no_leading_zeroes")),
            DateFormat: values.GetAttribute("date_format") as string,
            DatetimeFormat: values.GetAttribute("datetime_format") as string);
    }

    private static Argument Flag(IReadOnlyList<string> optionStrings, string dest, string help) =>
        new() { OptionStrings = optionStrings, Dest = dest, Action = ArgumentAction.StoreTrue, Help = help };
}

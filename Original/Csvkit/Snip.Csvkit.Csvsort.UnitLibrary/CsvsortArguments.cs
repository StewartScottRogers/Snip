using System.Numerics;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Arguments.Common;
using Snip.Csvkit.Arguments.Parsing;

namespace Snip.Csvkit.Csvsort;

/// <summary>
/// csvsort's parser (<c>csvkit/utilities/csvsort.py</c> lines 22-43 at tag 2.2.0): every common option, then
/// <c>-n</c>, <c>-c</c>, <c>-r</c>, <c>-i</c>, <c>-y</c> and <c>-I</c>; and what <c>main</c> reads from the
/// parsed values.
/// </summary>
public static class CsvsortArguments
{
    /// <summary>The tool's <c>description</c> (csvsort.py line 20).</summary>
    public const string Description = "Sort CSV files. Like the Unix \"sort\" command, but for tabular data.";

    /// <summary>The <c>argparser.error</c> message when standard input is a terminal and no file is given (csvsort.py lines 50-51).</summary>
    public const string NoInputError = "You must provide an input file or piped data.";

    /// <summary>Creates csvsort's parser, as <c>CSVKitUtility.__init__</c> and <c>add_arguments</c> build it.</summary>
    /// <param name="readEnvironmentVariable">Returns an environment variable's value, or <see langword="null"/>; read for <c>PYTHONIOENCODING</c>.</param>
    /// <returns>The parser.</returns>
    public static ArgumentParser CreateParser(Func<string, string?> readEnvironmentVariable)
    {
        ArgumentParser parser = CommonOptions.CreateParser("csvsort", Description, string.Empty, [], readEnvironmentVariable);
        parser.AddArgument(new Argument { OptionStrings = ["-n", "--names"], Dest = "names_only", Action = ArgumentAction.StoreTrue, Help = "Display column names and indices from the input CSV and exit." });
        parser.AddArgument(new Argument { OptionStrings = ["-c", "--columns"], Dest = "columns", Help = "A comma-separated list of column indices, names or ranges to sort by, e.g. \"1,id,3-5\". Defaults to all columns." });
        parser.AddArgument(new Argument { OptionStrings = ["-r", "--reverse"], Dest = "reverse", Action = ArgumentAction.StoreTrue, Help = "Sort in descending order." });
        parser.AddArgument(new Argument { OptionStrings = ["-i", "--ignore-case"], Dest = "ignore_case", Action = ArgumentAction.StoreTrue, Help = "Perform case-independent sorting." });
        parser.AddArgument(new Argument { OptionStrings = ["-y", "--snifflimit"], Dest = "sniff_limit", Type = ArgumentType.Int, Default = new BigInteger(1024), Help = "Limit CSV dialect sniffing to the specified number of bytes. Specify \"0\" to disable sniffing entirely, or \"-1\" to sniff the entire file." });
        parser.AddArgument(new Argument { OptionStrings = ["-I", "--no-inference"], Dest = "no_inference", Action = ArgumentAction.StoreTrue, Help = "Disable type inference (and --locale, --date-format, --datetime-format, --no-leading-zeroes) when parsing the input." });
        return parser;
    }

    /// <summary><c>self.args.sniff_limit if self.args.sniff_limit != -1 else None</c> (csvsort.py line 53).</summary>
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
}

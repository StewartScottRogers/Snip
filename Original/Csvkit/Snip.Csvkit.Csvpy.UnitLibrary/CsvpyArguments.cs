using System.Numerics;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Arguments.Common;
using Snip.Csvkit.Arguments.Parsing;

namespace Snip.Csvkit.Csvpy;

/// <summary>
/// csvpy's parser (<c>csvkit/utilities/csvpy.py</c> lines 11-32 at tag 2.2.0): the common options less
/// <c>-l</c>, <c>--zero</c> and <c>--add-bom</c>, then <c>--dict</c>, <c>--agate</c>,
/// <c>--no-number-ellipsis</c>, <c>-y</c> and <c>-I</c>; and what <c>main</c> reads from the parsed values.
/// </summary>
public static class CsvpyArguments
{
    /// <summary>The tool's <c>description</c> (csvpy.py line 12).</summary>
    public const string Description = "Load a CSV file into a CSV reader and then drop into a Python shell.";

    /// <summary>The <c>argparser.error</c> message when the input is standard input (csvpy.py lines 35-36).</summary>
    public const string StandardInputError = "csvpy cannot accept input as piped data via STDIN.";

    private static readonly string[] OverrideFlags = ["l", "zero", "add-bom"];

    /// <summary>Creates csvpy's parser, as <c>CSVKitUtility.__init__</c> and <c>add_arguments</c> build it.</summary>
    /// <param name="readEnvironmentVariable">Returns an environment variable's value, or <see langword="null"/>; read for <c>PYTHONIOENCODING</c>.</param>
    /// <returns>The parser.</returns>
    public static ArgumentParser CreateParser(Func<string, string?> readEnvironmentVariable)
    {
        ArgumentParser parser = CommonOptions.CreateParser("csvpy", Description, string.Empty, OverrideFlags, readEnvironmentVariable);
        parser.AddArgument(new Argument { OptionStrings = ["--dict"], Dest = "as_dict", Action = ArgumentAction.StoreTrue, Help = "Load the CSV file into a DictReader." });
        parser.AddArgument(new Argument { OptionStrings = ["--agate"], Dest = "as_agate", Action = ArgumentAction.StoreTrue, Help = "Load the CSV file into an agate table." });
        parser.AddArgument(new Argument { OptionStrings = ["--no-number-ellipsis"], Dest = "no_number_ellipsis", Action = ArgumentAction.StoreTrue, Help = "Disable the ellipsis if the max precision is exceeded." });
        parser.AddArgument(new Argument { OptionStrings = ["-y", "--snifflimit"], Dest = "sniff_limit", Type = ArgumentType.Int, Default = new BigInteger(1024), Help = "Limit CSV dialect sniffing to the specified number of bytes. Specify \"0\" to disable sniffing entirely, or \"-1\" to sniff the entire file." });
        parser.AddArgument(new Argument { OptionStrings = ["-I", "--no-inference"], Dest = "no_inference", Action = ArgumentAction.StoreTrue, Help = "Disable type inference (and --locale, --date-format, --datetime-format, --no-leading-zeroes) when parsing the input." });
        return parser;
    }

    /// <summary><c>self.args.sniff_limit if self.args.sniff_limit != -1 else None</c> (csvpy.py line 56).</summary>
    /// <param name="values">The parsed values.</param>
    /// <returns>The sniff limit, or <see langword="null"/> (None) to sniff the whole input.</returns>
    public static BigInteger? SniffLimit(CommonArguments values)
    {
        ArgumentNullException.ThrowIfNull(values);
        BigInteger limit = (BigInteger)values.GetAttribute("sniff_limit")!;
        return limit == BigInteger.MinusOne ? null : limit;
    }

    /// <summary>What <c>get_column_types</c> (<c>csvkit/cli.py</c> lines 352-389) reads from <c>self.args</c> for <c>--agate</c> (csvpy.py line 60).</summary>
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

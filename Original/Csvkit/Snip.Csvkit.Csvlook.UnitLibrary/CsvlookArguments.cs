using System.Numerics;
using Snip.Csvkit.Arguments.Common;
using Snip.Csvkit.Arguments.Parsing;

namespace Snip.Csvkit.Csvlook;

/// <summary>
/// csvlook's parser (<c>csvkit/utilities/csvlook.py</c> lines 12-35 at tag 2.2.0): every common option (its
/// <c>override_flags</c> is empty), then <c>--max-rows</c>, <c>--max-columns</c>, <c>--max-column-width</c>,
/// <c>--max-precision</c>, <c>--no-number-ellipsis</c>, <c>-y</c> and <c>-I</c>; and the one <c>argparser.error</c>
/// check its <c>main</c> makes.
/// </summary>
public static class CsvlookArguments
{
    /// <summary>The tool's <c>description</c>.</summary>
    public const string Description = "Render a CSV file in the console as a Markdown-compatible, fixed-width table.";

    /// <summary>The <c>argparser.error</c> message when standard input is a terminal and no file is given (csvlook.py lines 38-39).</summary>
    public const string InputError = "You must provide an input file or piped data.";

    /// <summary>Creates csvlook's parser, as <c>CSVKitUtility.__init__</c> and <c>add_arguments</c> build it.</summary>
    /// <param name="readEnvironmentVariable">Returns an environment variable's value, or <see langword="null"/>; read for <c>PYTHONIOENCODING</c>.</param>
    /// <returns>The parser.</returns>
    public static ArgumentParser CreateParser(Func<string, string?> readEnvironmentVariable)
    {
        ArgumentParser parser = CommonOptions.CreateParser("csvlook", Description, string.Empty, [], readEnvironmentVariable);
        parser.AddArgument(new Argument { OptionStrings = ["--max-rows"], Dest = "max_rows", Type = ArgumentType.Int, Help = "The maximum number of rows to display before truncating the data." });
        parser.AddArgument(new Argument { OptionStrings = ["--max-columns"], Dest = "max_columns", Type = ArgumentType.Int, Help = "The maximum number of columns to display before truncating the data." });
        parser.AddArgument(new Argument { OptionStrings = ["--max-column-width"], Dest = "max_column_width", Type = ArgumentType.Int, Help = "Truncate all columns to at most this width. The remainder will be replaced with ellipsis." });
        parser.AddArgument(new Argument { OptionStrings = ["--max-precision"], Dest = "max_precision", Type = ArgumentType.Int, Help = "The maximum number of decimal places to display. The remainder will be replaced with ellipsis." });
        parser.AddArgument(new Argument { OptionStrings = ["--no-number-ellipsis"], Dest = "no_number_ellipsis", Action = ArgumentAction.StoreTrue, Help = "Disable the ellipsis if --max-precision is exceeded." });
        parser.AddArgument(new Argument { OptionStrings = ["-y", "--snifflimit"], Dest = "sniff_limit", Type = ArgumentType.Int, Default = new BigInteger(1024), Help = "Limit CSV dialect sniffing to the specified number of bytes. Specify \"0\" to disable sniffing entirely, or \"-1\" to sniff the entire file." });
        parser.AddArgument(new Argument { OptionStrings = ["-I", "--no-inference"], Dest = "no_inference", Action = ArgumentAction.StoreTrue, Help = "Disable type inference (and --locale, --date-format, --datetime-format, --no-leading-zeroes) when parsing the input." });
        return parser;
    }
}

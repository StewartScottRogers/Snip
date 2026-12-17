using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Arguments.Common;
using Snip.Csvkit.Arguments.Parsing;

namespace Snip.Csvkit.Csvformat;

/// <summary>
/// csvformat's arguments, from csvkit 2.2.0's <c>csvkit/utilities/csvformat.py</c>: the common options less the
/// <c>--blanks</c> group (<c>override_flags = ['I']</c>), its own output options (<c>add_arguments</c>) and the
/// writer keyword arguments it builds from them (<c>_extract_csv_writer_kwargs</c>).
/// </summary>
public static class CsvformatArguments
{
    /// <summary>The tool's <c>description</c>.</summary>
    public const string Description = "Convert a CSV file to a custom output format.";

    /// <summary>The <c>--out-quoting</c> value of <c>QUOTE_NONNUMERIC</c>, which reads the input through an agate table.</summary>
    public const int NonNumericQuoting = 2;

    /// <summary>Creates csvformat's parser: <c>_init_common_parser</c> with <c>override_flags = ['I']</c>, then <c>add_arguments</c>.</summary>
    /// <param name="readEnvironmentVariable">Returns an environment variable's value, or <see langword="null"/> when unset.</param>
    /// <returns>The parser.</returns>
    public static ArgumentParser CreateParser(Func<string, string?> readEnvironmentVariable)
    {
        ArgumentParser parser = CommonOptions.CreateParser("csvformat", Description, string.Empty, ["I"], readEnvironmentVariable);
        parser.AddArgument(new Argument { OptionStrings = ["-E", "--skip-header"], Dest = "skip_header", Action = ArgumentAction.StoreTrue, Help = "Do not output a header row." });
        parser.AddArgument(new Argument { OptionStrings = ["-D", "--out-delimiter"], Dest = "out_delimiter", Help = "Delimiting character of the output file." });
        parser.AddArgument(new Argument { OptionStrings = ["-T", "--out-tabs"], Dest = "out_tabs", Action = ArgumentAction.StoreTrue, Help = "Specify that the output file is delimited with tabs. Overrides \"-D\"." });
        parser.AddArgument(new Argument { OptionStrings = ["-A", "--out-asv"], Dest = "out_asv", Action = ArgumentAction.StoreTrue, Help = "Specify that the output file is delimited with the ASCII unit separator and record separator. Overrides \"-T\", \"-D\" and \"-M\"." });
        parser.AddArgument(new Argument { OptionStrings = ["-Q", "--out-quotechar"], Dest = "out_quotechar", Help = "Character used to quote strings in the output file." });
        parser.AddArgument(new Argument { OptionStrings = ["-U", "--out-quoting"], Dest = "out_quoting", Type = ArgumentType.Int, Choices = CommonOptions.QuotingChoices, Help = "Quoting style used in the output file: 0 quote minimal, 1 quote all, 2 quote non-numeric, 3 quote none." });
        parser.AddArgument(new Argument { OptionStrings = ["-B", "--out-no-doublequote"], Dest = "out_doublequote", Action = ArgumentAction.StoreFalse, Help = "Whether or not double quotes are doubled in the output file." });
        parser.AddArgument(new Argument { OptionStrings = ["-P", "--out-escapechar"], Dest = "out_escapechar", Help = "Character used to escape the delimiter in the output file if --quoting 3 (\"Quote None\") is specified and to escape the QUOTECHAR if --out-no-doublequote is specified." });
        parser.AddArgument(new Argument { OptionStrings = ["-M", "--out-lineterminator"], Dest = "out_lineterminator", Help = "Character used to terminate lines in the output file." });
        return parser;
    }

    /// <summary>
    /// csvformat's <c>_extract_csv_writer_kwargs</c>: <c>-A</c> sets the unit separator delimiter over <c>-T</c>'s tab
    /// over a non-empty <c>-D</c>; <c>-A</c> sets the record separator line terminator over a non-empty <c>-M</c>;
    /// <c>-Q</c>, <c>-U</c>, <c>-B</c> and <c>-P</c> are passed whenever they are not None.
    /// </summary>
    /// <param name="values">The parsed arguments.</param>
    /// <returns>The writer's dialect keyword arguments.</returns>
    public static CsvDialectOptions ExtractCsvWriterOptions(CommonArguments values)
    {
        ArgumentNullException.ThrowIfNull(values);
        bool asv = CommonArguments.IsTrue(values.GetAttribute("out_asv"));
        return new CsvDialectOptions
        {
            Delimiter = asv ? "\x1f" : CommonArguments.IsTrue(values.GetAttribute("out_tabs")) ? "\t" : NonEmpty(values.GetAttribute("out_delimiter")),
            LineTerminator = asv ? "\x1e" : NonEmpty(values.GetAttribute("out_lineterminator")),
            QuoteChar = values.GetAttribute("out_quotechar") as string,
            Quoting = values.GetAttribute("out_quoting") is BigInteger quoting ? (CsvQuoting)(int)quoting : null,
            DoubleQuote = values.GetAttribute("out_doublequote") as bool?,
            EscapeChar = values.GetAttribute("out_escapechar") as string,
        };
    }

    private static string? NonEmpty(object? value) => CommonArguments.IsTrue(value) ? (string?)value : null;
}

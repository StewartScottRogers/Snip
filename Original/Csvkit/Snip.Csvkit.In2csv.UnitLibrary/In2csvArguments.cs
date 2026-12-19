using System.Numerics;
using Snip.Csvkit.Arguments.Common;
using Snip.Csvkit.Arguments.Parsing;

namespace Snip.Csvkit.In2csv;

/// <summary>
/// in2csv's parser (<c>csvkit/utilities/in2csv.py</c> lines 22-66 at tag 2.2.0): the common options less the
/// single <c>FILE</c>, then its own <c>FILE</c>, <c>-f</c>, <c>-s</c>, <c>-k</c>, <c>-n</c>, the Excel options,
/// <c>-y</c> and <c>-I</c>; and how <c>main</c> chooses the format (lines 90-111), with its three
/// <c>argparser.error</c> checks.
/// </summary>
public static class In2csvArguments
{
    /// <summary>The tool's <c>description</c>.</summary>
    public const string Description = "Convert common, but less awesome, tabular data formats to CSV.";

    /// <summary>The tool's <c>epilog</c>.</summary>
    public const string Epilog = "Some command-line flags only pertain to specific input formats.";

    /// <summary>The error when no format is given and the input is standard input (in2csv.py line 99).</summary>
    public const string StandardInputNeedsFormatError = "You must specify a format when providing input as piped data via STDIN.";

    /// <summary>The error when the file's extension names no format (in2csv.py lines 102-103).</summary>
    public const string UnknownFormatError = "Unable to automatically determine the format of the input file. Try specifying a format with --format.";

    /// <summary>The error when <c>-n</c> is given for a format that is not Excel's (in2csv.py line 111).</summary>
    public const string NamesOnlyError = "You cannot use the -n or --names options with non-Excel files.";

    /// <summary><c>SUPPORTED_FORMATS</c> (in2csv.py line 19).</summary>
    public static IReadOnlyList<string> SupportedFormats { get; } = ["csv", "dbf", "fixed", "geojson", "json", "ndjson", "xls", "xlsx"];

    private static readonly string[] OverrideFlags = ["f"];

    private static readonly Dictionary<string, string> GuessedFormats = new(StringComparer.Ordinal)
    {
        ["csv"] = "csv",
        ["dbf"] = "dbf",
        ["fixed"] = "fixed",
        ["xls"] = "xls",
        ["xlsx"] = "xlsx",
        ["json"] = "json",
        ["js"] = "json",
    };

    /// <summary>Creates in2csv's parser, as <c>CSVKitUtility.__init__</c> and <c>add_arguments</c> build it.</summary>
    /// <param name="readEnvironmentVariable">Returns an environment variable's value, or <see langword="null"/>; read for <c>PYTHONIOENCODING</c>.</param>
    /// <returns>The parser.</returns>
    public static ArgumentParser CreateParser(Func<string, string?> readEnvironmentVariable)
    {
        ArgumentParser parser = CommonOptions.CreateParser("in2csv", Description, Epilog, OverrideFlags, readEnvironmentVariable);
        parser.AddArgument(new Argument { Metavar = "FILE", Nargs = ArgumentNargs.Optional, Dest = "input_path", Help = "The CSV file to operate on. If omitted, will accept input as piped data via STDIN." });
        parser.AddArgument(new Argument { OptionStrings = ["-f", "--format"], Dest = "filetype", Choices = [.. SupportedFormats], Help = "The format of the input file. If not specified will be inferred from the file type." });
        parser.AddArgument(new Argument { OptionStrings = ["-s", "--schema"], Dest = "schema", Help = "Specify a CSV-formatted schema file for converting fixed-width files. See web documentation." });
        parser.AddArgument(new Argument { OptionStrings = ["-k", "--key"], Dest = "key", Help = "Specify a top-level key to look within for a list of objects to be converted when processing JSON." });
        parser.AddArgument(new Argument { OptionStrings = ["-n", "--names"], Dest = "names_only", Action = ArgumentAction.StoreTrue, Help = "Display sheet names from the input Excel file." });
        parser.AddArgument(new Argument { OptionStrings = ["--sheet"], Dest = "sheet", Help = "The name of the Excel sheet to operate on." });
        parser.AddArgument(new Argument { OptionStrings = ["--write-sheets"], Dest = "write_sheets", Help = "The names of the Excel sheets to write to files, or \"-\" to write all sheets." });
        parser.AddArgument(new Argument { OptionStrings = ["--use-sheet-names"], Dest = "use_sheet_names", Action = ArgumentAction.StoreTrue, Help = "Use the sheet names as file names when --write-sheets is set." });
        parser.AddArgument(new Argument { OptionStrings = ["--reset-dimensions"], Dest = "reset_dimensions", Action = ArgumentAction.StoreTrue, Help = "Ignore the sheet dimensions provided by the XLSX file." });
        parser.AddArgument(new Argument { OptionStrings = ["--encoding-xls"], Dest = "encoding_xls", Help = "Specify the encoding of the input XLS file." });
        parser.AddArgument(new Argument { OptionStrings = ["-y", "--snifflimit"], Dest = "sniff_limit", Type = ArgumentType.Int, Default = new BigInteger(1024), Help = "Limit CSV dialect sniffing to the specified number of bytes. Specify \"0\" to disable sniffing entirely, or \"-1\" to sniff the entire file." });
        parser.AddArgument(new Argument { OptionStrings = ["-I", "--no-inference"], Dest = "no_inference", Action = ArgumentAction.StoreTrue, Help = "Disable type inference (and --locale, --date-format, --datetime-format, --no-leading-zeroes) when parsing CSV input." });
        return parser;
    }

    /// <summary>
    /// <c>convert.guess_format(filename)</c> (<c>csvkit/convert/__init__.py</c>): <c>fixed</c> with no period, the
    /// lowered text after the last period when it is <c>csv</c>, <c>dbf</c>, <c>fixed</c>, <c>xls</c> or <c>xlsx</c>,
    /// <c>json</c> for <c>json</c> or <c>js</c>, else <see langword="null"/>.
    /// </summary>
    /// <param name="filename">The <c>FILE</c> operand.</param>
    /// <returns>The format, or <see langword="null"/>.</returns>
    public static string? GuessFormat(string filename)
    {
        ArgumentNullException.ThrowIfNull(filename);
        int lastPeriod = filename.LastIndexOf('.');
        if (lastPeriod < 0)
        {
            return "fixed";
        }

        return GuessedFormats.GetValueOrDefault(filename[(lastPeriod + 1)..].ToLowerInvariant());
    }

    /// <summary>
    /// <c>main</c>'s choice of format (in2csv.py lines 90-111): <c>-f</c>, else <c>fixed</c> under <c>-s</c>, else
    /// <c>json</c> under <c>-k</c>, else the file's extension; and the <c>argparser.error</c> a choice ends in.
    /// </summary>
    /// <param name="values">The parsed values.</param>
    /// <returns>The format, or the error message.</returns>
    public static (string? Format, string? Error) ChooseFormat(CommonArguments values)
    {
        ArgumentNullException.ThrowIfNull(values);
        (string? format, string? error) = GivenOrGuessedFormat(values);
        if (error is null && CommonArguments.IsTrue(values.GetAttribute("names_only")) && format is not ("xls" or "xlsx"))
        {
            return (null, NamesOnlyError);
        }

        return (format, error);
    }

    private static (string? Format, string? Error) GivenOrGuessedFormat(CommonArguments values)
    {
        string? implied = ImpliedFormat(values);
        if (implied is not null)
        {
            return (implied, null);
        }

        string? path = values.GetAttribute("input_path") as string;
        if (string.IsNullOrEmpty(path) || path == "-")
        {
            return (null, StandardInputNeedsFormatError);
        }

        string? guessed = GuessFormat(path);
        return guessed is null ? (null, UnknownFormatError) : (guessed, null);
    }

    /// <summary>Lines 91-96: <c>-f</c>, else <c>fixed</c> under <c>-s</c>, else <c>json</c> under <c>-k</c>, else none.</summary>
    private static string? ImpliedFormat(CommonArguments values)
    {
        if (CommonArguments.IsTrue(values.GetAttribute("filetype")))
        {
            return (string)values.GetAttribute("filetype")!;
        }

        if (CommonArguments.IsTrue(values.GetAttribute("schema")))
        {
            return "fixed";
        }

        return CommonArguments.IsTrue(values.GetAttribute("key")) ? "json" : null;
    }
}

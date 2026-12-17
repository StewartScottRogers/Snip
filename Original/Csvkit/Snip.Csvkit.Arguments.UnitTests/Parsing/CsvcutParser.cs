using System.Numerics;
using Snip.Csvkit.Arguments.Parsing;

namespace Snip.Csvkit.Arguments.UnitTests.Parsing;

/// <summary>
/// csvcut 2.2.0's parser: csvkit/cli.py's _init_common_parser with override_flags ['L', 'I']
/// (lines 166-267) and csvkit/utilities/csvcut.py's add_arguments (lines 23-37).
/// </summary>
internal static class CsvcutParser
{
    internal static ArgumentParser Create()
    {
        ArgumentParser parser = new("csvcut")
        {
            Description = "Filter and truncate CSV files. Like the Unix \"cut\" command, but for tabular data.",
            Epilog = string.Empty,
        };
        parser.AddArgument(new Argument { Dest = "input_path", Metavar = "FILE", Nargs = ArgumentNargs.Optional, Help = "The CSV file to operate on. If omitted, will accept input as piped data via STDIN." });
        parser.AddArgument(new Argument { OptionStrings = ["-d", "--delimiter"], Dest = "delimiter", Help = "Delimiting character of the input CSV file." });
        parser.AddArgument(new Argument { OptionStrings = ["-t", "--tabs"], Dest = "tabs", Action = ArgumentAction.StoreTrue, Help = "Specify that the input CSV file is delimited with tabs. Overrides \"-d\"." });
        parser.AddArgument(new Argument { OptionStrings = ["-q", "--quotechar"], Dest = "quotechar", Help = "Character used to quote strings in the input CSV file." });
        parser.AddArgument(new Argument { OptionStrings = ["-u", "--quoting"], Dest = "quoting", Type = ArgumentType.Int, Choices = [new BigInteger(0), new BigInteger(1), new BigInteger(2), new BigInteger(3)], Help = "Quoting style used in the input CSV file: 0 quote minimal, 1 quote all, 2 quote non-numeric, 3 quote none." });
        parser.AddArgument(new Argument { OptionStrings = ["-b", "--no-doublequote"], Dest = "doublequote", Action = ArgumentAction.StoreFalse, Help = "Whether or not double quotes are doubled in the input CSV file." });
        parser.AddArgument(new Argument { OptionStrings = ["-p", "--escapechar"], Dest = "escapechar", Help = "Character used to escape the delimiter if --quoting 3 (\"quote none\") is specified and to escape the QUOTECHAR if --no-doublequote is specified." });
        parser.AddArgument(new Argument { OptionStrings = ["-z", "--maxfieldsize"], Dest = "field_size_limit", Type = ArgumentType.Int, Help = "Maximum length of a single field in the input CSV file." });
        parser.AddArgument(new Argument { OptionStrings = ["-e", "--encoding"], Dest = "encoding", Default = "utf-8-sig", Help = "Specify the encoding of the input CSV file." });
        parser.AddArgument(new Argument { OptionStrings = ["-S", "--skipinitialspace"], Dest = "skipinitialspace", Action = ArgumentAction.StoreTrue, Help = "Ignore whitespace immediately following the delimiter." });
        parser.AddArgument(new Argument { OptionStrings = ["-H", "--no-header-row"], Dest = "no_header_row", Action = ArgumentAction.StoreTrue, Help = "Specify that the input CSV file has no header row. Will create default headers (a,b,c,...)." });
        parser.AddArgument(new Argument { OptionStrings = ["-K", "--skip-lines"], Dest = "skip_lines", Type = ArgumentType.Int, Default = BigInteger.Zero, Help = "Specify the number of initial lines to skip before the header row (e.g. comments, copyright notices, empty rows)." });
        parser.AddArgument(new Argument { OptionStrings = ["-v", "--verbose"], Dest = "verbose", Action = ArgumentAction.StoreTrue, Help = "Print detailed tracebacks when errors occur." });
        parser.AddArgument(new Argument { OptionStrings = ["-l", "--linenumbers"], Dest = "line_numbers", Action = ArgumentAction.StoreTrue, Help = "Insert a column of line numbers at the front of the output. Useful when piping to grep or as a simple primary key." });
        parser.AddArgument(new Argument { OptionStrings = ["--add-bom"], Dest = "add_bom", Action = ArgumentAction.StoreTrue, Help = "Add the UTF-8 byte-order mark (BOM) to the output, for Excel compatibility" });
        parser.AddArgument(new Argument { OptionStrings = ["--zero"], Dest = "zero_based", Action = ArgumentAction.StoreTrue, Help = "When interpreting or displaying column numbers, use zero-based numbering instead of the default 1-based numbering." });
        parser.AddArgument(new Argument { OptionStrings = ["-V", "--version"], Action = ArgumentAction.Version, Version = "%(prog)s 2.2.0", Help = "Display version information and exit." });
        parser.AddArgument(new Argument { OptionStrings = ["-n", "--names"], Dest = "names_only", Action = ArgumentAction.StoreTrue, Help = "Display column names and indices from the input CSV and exit." });
        parser.AddArgument(new Argument { OptionStrings = ["-c", "--columns"], Dest = "columns", Help = "A comma-separated list of column indices, names or ranges to be extracted, e.g. \"1,id,3-5\". Defaults to all columns." });
        parser.AddArgument(new Argument { OptionStrings = ["-C", "--not-columns"], Dest = "not_columns", Help = "A comma-separated list of column indices, names or ranges to be excluded, e.g. \"1,id,3-5\". Defaults to no columns." });
        parser.AddArgument(new Argument { OptionStrings = ["-x", "--delete-empty-rows"], Dest = "delete_empty", Action = ArgumentAction.StoreTrue, Help = "After cutting, delete rows which are completely empty." });
        return parser;
    }

    internal static ArgumentParserConsole Console(string? columns = null) =>
        new(name => name == "COLUMNS" ? columns : null, false, 0);
}

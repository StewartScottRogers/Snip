using System.Numerics;
using Snip.Csvkit.Arguments.Parsing;

namespace Snip.Csvkit.Arguments.Common;

/// <summary>
/// csvkit 2.2.0's <c>CSVKitUtility._init_common_parser</c> (<c>csvkit/cli.py</c> lines 159-267): the
/// parser every csvkit tool starts from, with the common options its <c>override_flags</c> leaves in.
/// </summary>
public static class CommonOptions
{
    /// <summary>The <c>-e</c>/<c>--encoding</c> default when <c>PYTHONIOENCODING</c> is unset (cli.py line 207).</summary>
    public const string DefaultEncoding = "utf-8-sig";

    /// <summary>
    /// <c>QUOTING_CHOICES</c> (cli.py line 29): every <c>csv.QUOTE_*</c> constant, sorted. CPython 3.14's
    /// <c>csv</c> has six, <c>QUOTE_MINIMAL</c> (0) to <c>QUOTE_NOTNULL</c> (5) (ADR-0080).
    /// </summary>
    public static IReadOnlyList<object> QuotingChoices { get; } =
        [new BigInteger(0), new BigInteger(1), new BigInteger(2), new BigInteger(3), new BigInteger(4), new BigInteger(5)];

    /// <summary>
    /// Creates a tool's parser with the common options, as <c>_init_common_parser</c> does: each common
    /// argument whose flag is in <paramref name="overrideFlags"/> is left out; <c>-V</c>/<c>--version</c> always stays.
    /// </summary>
    /// <param name="prog">The tool's name, such as <c>csvcut</c>.</param>
    /// <param name="description">The tool's <c>description</c>.</param>
    /// <param name="epilog">The tool's <c>epilog</c>.</param>
    /// <param name="overrideFlags">
    /// The tool's <c>override_flags</c>, matched by Python list membership: <c>f</c> (the <c>FILE</c> operand),
    /// <c>d</c>, <c>t</c>, <c>q</c>, <c>u</c>, <c>b</c>, <c>p</c>, <c>z</c>, <c>e</c>, <c>L</c>, <c>S</c>,
    /// <c>I</c> (<c>--blanks</c>, <c>--null-value</c>, <c>--date-format</c>, <c>--datetime-format</c>,
    /// <c>--no-leading-zeroes</c>), <c>H</c>, <c>K</c>, <c>v</c>, <c>l</c>, <c>add-bom</c> and <c>zero</c>.
    /// </param>
    /// <param name="readEnvironmentVariable">Returns an environment variable's value, or <see langword="null"/> when unset; read for <c>PYTHONIOENCODING</c>.</param>
    /// <returns>The parser, ready for the tool's own arguments.</returns>
    public static ArgumentParser CreateParser(
        string prog,
        string description,
        string epilog,
        IReadOnlyCollection<string> overrideFlags,
        Func<string, string?> readEnvironmentVariable)
    {
        ArgumentNullException.ThrowIfNull(overrideFlags);
        ArgumentNullException.ThrowIfNull(readEnvironmentVariable);
        ArgumentParser parser = new(prog) { Description = description, Epilog = epilog };
        string encoding = readEnvironmentVariable("PYTHONIOENCODING") ?? DefaultEncoding;
        foreach ((string flag, Argument[] arguments) in CommonArguments(encoding))
        {
            if (overrideFlags.Contains(flag))
            {
                continue;
            }

            foreach (Argument argument in arguments)
            {
                parser.AddArgument(argument);
            }
        }

        parser.AddArgument(new Argument { OptionStrings = ["-V", "--version"], Action = ArgumentAction.Version, Version = "%(prog)s 2.2.0", Help = "Display version information and exit." });
        return parser;
    }

    private static (string Flag, Argument[] Arguments)[] CommonArguments(string encoding) =>
    [
        ("f", [new Argument { Dest = "input_path", Metavar = "FILE", Nargs = ArgumentNargs.Optional, Help = "The CSV file to operate on. If omitted, will accept input as piped data via STDIN." }]),
        ("d", [new Argument { OptionStrings = ["-d", "--delimiter"], Dest = "delimiter", Help = "Delimiting character of the input CSV file." }]),
        ("t", [new Argument { OptionStrings = ["-t", "--tabs"], Dest = "tabs", Action = ArgumentAction.StoreTrue, Help = "Specify that the input CSV file is delimited with tabs. Overrides \"-d\"." }]),
        ("q", [new Argument { OptionStrings = ["-q", "--quotechar"], Dest = "quotechar", Help = "Character used to quote strings in the input CSV file." }]),
        ("u", [new Argument { OptionStrings = ["-u", "--quoting"], Dest = "quoting", Type = ArgumentType.Int, Choices = QuotingChoices, Help = "Quoting style used in the input CSV file: 0 quote minimal, 1 quote all, 2 quote non-numeric, 3 quote none." }]),
        ("b", [new Argument { OptionStrings = ["-b", "--no-doublequote"], Dest = "doublequote", Action = ArgumentAction.StoreFalse, Help = "Whether or not double quotes are doubled in the input CSV file." }]),
        ("p", [new Argument { OptionStrings = ["-p", "--escapechar"], Dest = "escapechar", Help = "Character used to escape the delimiter if --quoting 3 (\"quote none\") is specified and to escape the QUOTECHAR if --no-doublequote is specified." }]),
        ("z", [new Argument { OptionStrings = ["-z", "--maxfieldsize"], Dest = "field_size_limit", Type = ArgumentType.Int, Help = "Maximum length of a single field in the input CSV file." }]),
        ("e", [new Argument { OptionStrings = ["-e", "--encoding"], Dest = "encoding", Default = encoding, Help = "Specify the encoding of the input CSV file." }]),
        ("L", [new Argument { OptionStrings = ["-L", "--locale"], Dest = "locale", Default = "en_US", Help = "Specify the locale (en_US) of any formatted numbers." }]),
        ("S", [new Argument { OptionStrings = ["-S", "--skipinitialspace"], Dest = "skipinitialspace", Action = ArgumentAction.StoreTrue, Help = "Ignore whitespace immediately following the delimiter." }]),
        ("I",
        [
            new Argument { OptionStrings = ["--blanks"], Dest = "blanks", Action = ArgumentAction.StoreTrue, Help = "Do not convert \"\", \"na\", \"n/a\", \"none\", \"null\", \".\" to NULL." },
            new Argument { OptionStrings = ["--null-value"], Dest = "null_values", Nargs = ArgumentNargs.OneOrMore, Default = new List<object?>(), Help = "Convert this value to NULL. --null-value can be specified multiple times." },
            new Argument { OptionStrings = ["--date-format"], Dest = "date_format", Help = "Specify a strptime date format string like \"%%m/%%d/%%Y\"." },
            new Argument { OptionStrings = ["--datetime-format"], Dest = "datetime_format", Help = "Specify a strptime datetime format string like \"%%m/%%d/%%Y %%I:%%M %%p\"." },
            new Argument { OptionStrings = ["--no-leading-zeroes"], Dest = "no_leading_zeroes", Action = ArgumentAction.StoreTrue, Help = "Do not convert a numeric value with leading zeroes to a number." },
        ]),
        ("H", [new Argument { OptionStrings = ["-H", "--no-header-row"], Dest = "no_header_row", Action = ArgumentAction.StoreTrue, Help = "Specify that the input CSV file has no header row. Will create default headers (a,b,c,...)." }]),
        ("K", [new Argument { OptionStrings = ["-K", "--skip-lines"], Dest = "skip_lines", Type = ArgumentType.Int, Default = BigInteger.Zero, Help = "Specify the number of initial lines to skip before the header row (e.g. comments, copyright notices, empty rows)." }]),
        ("v", [new Argument { OptionStrings = ["-v", "--verbose"], Dest = "verbose", Action = ArgumentAction.StoreTrue, Help = "Print detailed tracebacks when errors occur." }]),
        ("l", [new Argument { OptionStrings = ["-l", "--linenumbers"], Dest = "line_numbers", Action = ArgumentAction.StoreTrue, Help = "Insert a column of line numbers at the front of the output. Useful when piping to grep or as a simple primary key." }]),
        ("add-bom", [new Argument { OptionStrings = ["--add-bom"], Dest = "add_bom", Action = ArgumentAction.StoreTrue, Help = "Add the UTF-8 byte-order mark (BOM) to the output, for Excel compatibility" }]),
        ("zero", [new Argument { OptionStrings = ["--zero"], Dest = "zero_based", Action = ArgumentAction.StoreTrue, Help = "When interpreting or displaying column numbers, use zero-based numbering instead of the default 1-based numbering." }]),
    ];
}

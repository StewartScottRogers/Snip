using Snip.Csvkit.Arguments.Common;
using Snip.Csvkit.Arguments.Parsing;

namespace Snip.Csvkit.Csvgrep;

/// <summary>
/// csvgrep's parser and the checks <c>CSVGrep.main</c> makes on its values (<c>csvkit/utilities/csvgrep.py</c>
/// lines 13-55 at tag 2.2.0): the common options less <c>-L</c> and the <c>--blanks</c> group, then its own.
/// </summary>
public static class CsvgrepArguments
{
    /// <summary>The tool's <c>description</c> (line 14).</summary>
    public const string Description = "Search CSV files. Like the Unix \"grep\" command, but for tabular data.";

    /// <summary>The <c>argparser.error</c> message when <c>-c</c> is missing or empty (line 52).</summary>
    public const string NoColumnsMessage = "You must specify at least one column to search using the -c option.";

    /// <summary>The <c>argparser.error</c> message when none of <c>-r</c>, <c>-m</c> and <c>-f</c> is given (line 55).</summary>
    public const string NoPatternMessage = "One of -r, -m or -f must be specified, unless using the -n option.";

    private static readonly string[] OverrideFlags = ["L", "I"];

    /// <summary>Creates csvgrep's parser, as <c>CSVKitUtility.__init__</c> and <c>add_arguments</c> (lines 17-40) build it.</summary>
    /// <param name="readEnvironmentVariable">Returns an environment variable's value, or <see langword="null"/>; read for <c>PYTHONIOENCODING</c>.</param>
    /// <returns>The parser.</returns>
    /// <remarks>
    /// <c>-f</c> is <c>type=FileType('r')</c> upstream; here it keeps the path, and <see cref="MatchFile"/> opens it
    /// straight after parsing, before anything else reads the arguments.
    /// </remarks>
    public static ArgumentParser CreateParser(Func<string, string?> readEnvironmentVariable)
    {
        ArgumentParser parser = CommonOptions.CreateParser("csvgrep", Description, string.Empty, OverrideFlags, readEnvironmentVariable);
        parser.AddArgument(new Argument { OptionStrings = ["-n", "--names"], Dest = "names_only", Action = ArgumentAction.StoreTrue, Help = "Display column names and indices from the input CSV and exit." });
        parser.AddArgument(new Argument { OptionStrings = ["-c", "--columns"], Dest = "columns", Help = "A comma-separated list of column indices, names or ranges to be searched, e.g. \"1,id,3-5\"." });
        parser.AddArgument(new Argument { OptionStrings = ["-m", "--match"], Dest = "pattern", Help = "A string to search for." });
        parser.AddArgument(new Argument { OptionStrings = ["-r", "--regex"], Dest = "regex", Help = "A regular expression to match." });
        parser.AddArgument(new Argument { OptionStrings = ["-f", "--file"], Dest = "matchfile", Help = "A path to a file. For each row, if any line in the file (stripped of line separators) is an exact match of the cell value, the row matches." });
        parser.AddArgument(new Argument { OptionStrings = ["-i", "--invert-match"], Dest = "inverse", Action = ArgumentAction.StoreTrue, Help = "Select non-matching rows, instead of matching rows." });
        parser.AddArgument(new Argument { OptionStrings = ["-a", "--any-match"], Dest = "any_match", Action = ArgumentAction.StoreTrue, Help = "Select rows in which any column matches, instead of all columns." });
        return parser;
    }

    /// <summary>The <c>argparser.error</c> checks of <c>main</c> (lines 51-55), in order.</summary>
    /// <param name="arguments">The parsed arguments.</param>
    /// <returns>The error message, or <see langword="null"/> when the arguments pass.</returns>
    public static string? FindArgumentError(CommonArguments arguments)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        if (!CommonArguments.IsTrue(arguments.GetAttribute("columns")))
        {
            return NoColumnsMessage;
        }

        return arguments.GetAttribute("regex") is null && arguments.GetAttribute("pattern") is null && arguments.GetAttribute("matchfile") is null
            ? NoPatternMessage
            : null;
    }
}

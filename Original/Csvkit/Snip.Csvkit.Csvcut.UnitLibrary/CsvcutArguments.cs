using Snip.Csvkit.Arguments.Parsing;

namespace Snip.Csvkit.Csvcut;

/// <summary>
/// csvcut's parser (<c>csvkit/utilities/csvcut.py</c> lines 17-37 at tag 2.2.0): the common options less
/// <c>-L</c> and the <c>--blanks</c> group, then <c>-n</c>, <c>-c</c>, <c>-C</c> and <c>-x</c>.
/// csvcut's <c>main</c> makes no <c>argparser.error</c> check of its own.
/// </summary>
public static class CsvcutArguments
{
    /// <summary>The tool's <c>description</c>.</summary>
    public const string Description = "Filter and truncate CSV files. Like the Unix \"cut\" command, but for tabular data.";

    private static readonly string[] OverrideFlags = ["L", "I"];

    /// <summary>Creates csvcut's parser, as <c>CSVKitUtility.__init__</c> and <c>add_arguments</c> build it.</summary>
    /// <param name="readEnvironmentVariable">Returns an environment variable's value, or <see langword="null"/>; read for <c>PYTHONIOENCODING</c>.</param>
    /// <returns>The parser.</returns>
    public static ArgumentParser CreateParser(Func<string, string?> readEnvironmentVariable)
    {
        ArgumentParser parser = Arguments.Common.CommonOptions.CreateParser("csvcut", Description, string.Empty, OverrideFlags, readEnvironmentVariable);
        parser.AddArgument(new Argument { OptionStrings = ["-n", "--names"], Dest = "names_only", Action = ArgumentAction.StoreTrue, Help = "Display column names and indices from the input CSV and exit." });
        parser.AddArgument(new Argument { OptionStrings = ["-c", "--columns"], Dest = "columns", Help = "A comma-separated list of column indices, names or ranges to be extracted, e.g. \"1,id,3-5\". Defaults to all columns." });
        parser.AddArgument(new Argument { OptionStrings = ["-C", "--not-columns"], Dest = "not_columns", Help = "A comma-separated list of column indices, names or ranges to be excluded, e.g. \"1,id,3-5\". Defaults to no columns." });
        parser.AddArgument(new Argument { OptionStrings = ["-x", "--delete-empty-rows"], Dest = "delete_empty", Action = ArgumentAction.StoreTrue, Help = "After cutting, delete rows which are completely empty." });
        return parser;
    }
}

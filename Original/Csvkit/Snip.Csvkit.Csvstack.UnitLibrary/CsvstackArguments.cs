using Snip.Csvkit.Arguments.Common;
using Snip.Csvkit.Arguments.Parsing;

namespace Snip.Csvkit.Csvstack;

/// <summary>
/// csvstack's parser (<c>csvkit/utilities/csvstack.py</c> lines 23-41 at tag 2.2.0): the common options less
/// the single <c>FILE</c>, <c>-L</c> and the <c>--blanks</c> group, then <c>FILE ...</c> (default <c>-</c>),
/// <c>-g</c>, <c>-n</c> and <c>--filenames</c>; and the one <c>argparser.error</c> check its <c>main</c> makes.
/// </summary>
public static class CsvstackArguments
{
    /// <summary>The tool's <c>description</c>.</summary>
    public const string Description = "Stack up the rows from multiple CSV files, optionally adding a grouping value.";

    /// <summary>The <c>argparser.error</c> message when <c>-g</c> names fewer or more groups than files (csvstack.py lines 52-54).</summary>
    public const string GroupCountError = "The number of grouping values must be equal to the number of CSV files being stacked.";

    private static readonly string[] OverrideFlags = ["f", "L", "I"];

    /// <summary>Creates csvstack's parser, as <c>CSVKitUtility.__init__</c> and <c>add_arguments</c> build it.</summary>
    /// <param name="readEnvironmentVariable">Returns an environment variable's value, or <see langword="null"/>; read for <c>PYTHONIOENCODING</c>.</param>
    /// <returns>The parser.</returns>
    public static ArgumentParser CreateParser(Func<string, string?> readEnvironmentVariable)
    {
        ArgumentParser parser = CommonOptions.CreateParser("csvstack", Description, string.Empty, OverrideFlags, readEnvironmentVariable);
        parser.AddArgument(new Argument { Metavar = "FILE", Nargs = ArgumentNargs.ZeroOrMore, Dest = "input_paths", Default = new List<object?> { "-" }, Help = "The CSV file(s) to operate on. If omitted, will accept input as piped data via STDIN." });
        parser.AddArgument(new Argument { OptionStrings = ["-g", "--groups"], Dest = "groups", Help = "A comma-separated list of values to add as \"grouping factors\", one per CSV being stacked. These are added to the output as a new column. You may specify a name for the new column using the -n flag." });
        parser.AddArgument(new Argument { OptionStrings = ["-n", "--group-name"], Dest = "group_name", Help = "A name for the grouping column, e.g. \"year\". Only used when also specifying -g." });
        parser.AddArgument(new Argument { OptionStrings = ["--filenames"], Dest = "group_by_filenames", Action = ArgumentAction.StoreTrue, Help = "Use the filename of each input file as its grouping value. When specified, -g will be ignored." });
        return parser;
    }

    /// <summary>The <c>FILE ...</c> operands, or <c>['-']</c> when none were given.</summary>
    /// <param name="values">The parsed values.</param>
    /// <returns>The input paths.</returns>
    public static IReadOnlyList<string> InputPaths(CommonArguments values)
    {
        ArgumentNullException.ThrowIfNull(values);
        return [.. ((IEnumerable<object?>)values.GetAttribute("input_paths")!).Cast<string>()];
    }

    /// <summary>
    /// The grouping values <c>-g</c> gives, split on commas, or <see langword="null"/> when <c>-g</c> is absent or
    /// <c>--filenames</c> overrides it (csvstack.py lines 49-56).
    /// </summary>
    /// <param name="values">The parsed values.</param>
    /// <returns>The groups, or <see langword="null"/>.</returns>
    public static IReadOnlyList<string>? Groups(CommonArguments values)
    {
        ArgumentNullException.ThrowIfNull(values);
        return values.GetAttribute("groups") is string groups && !CommonArguments.IsTrue(values.GetAttribute("group_by_filenames"))
            ? groups.Split(',')
            : null;
    }

    /// <summary>csvstack's own <c>argparser.error</c> check: <c>-g</c> must give one value per file (csvstack.py lines 52-54).</summary>
    /// <param name="values">The parsed values.</param>
    /// <returns>The error message, or <see langword="null"/> when the arguments pass.</returns>
    public static string? FindArgumentError(CommonArguments values)
    {
        IReadOnlyList<string>? groups = Groups(values);
        return groups is not null && groups.Count != InputPaths(values).Count ? GroupCountError : null;
    }
}

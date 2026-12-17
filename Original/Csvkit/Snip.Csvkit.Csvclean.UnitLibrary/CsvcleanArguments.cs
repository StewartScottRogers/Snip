using Snip.Csvkit.Arguments.Common;
using Snip.Csvkit.Arguments.Parsing;

namespace Snip.Csvkit.Csvclean;

/// <summary>
/// csvclean's parser and the checks <c>CSVClean.main</c> makes on its values (<c>csvkit/utilities/csvclean.py</c>
/// lines 11-66 at tag 2.2.0): the common options less <c>-L</c> and the <c>--blanks</c> group, then its own.
/// </summary>
public static class CsvcleanArguments
{
    /// <summary>The tool's <c>description</c> (line 12).</summary>
    public const string Description = "Report and fix common errors in a CSV file.";

    /// <summary>The <c>argparser.error</c> message when no check or fix is enabled (line 61).</summary>
    public const string NoChecksOrFixesMessage = "No checks or fixes were enabled. See available options with: csvclean --help";

    /// <summary>The <c>argparser.error</c> message when both short-row fixes are given (line 64).</summary>
    public const string JoinAndFillMessage = "The --join-short-rows and --fill-short-rows options are mutually exclusive.";

    private static readonly string[] OverrideFlags = ["L", "I"];

    /// <summary>Creates csvclean's parser, as <c>CSVKitUtility.__init__</c> and <c>add_arguments</c> (lines 15-45) build it.</summary>
    /// <param name="readEnvironmentVariable">Returns an environment variable's value, or <see langword="null"/>; read for <c>PYTHONIOENCODING</c>.</param>
    /// <returns>The parser.</returns>
    public static ArgumentParser CreateParser(Func<string, string?> readEnvironmentVariable)
    {
        ArgumentParser parser = CommonOptions.CreateParser("csvclean", Description, string.Empty, OverrideFlags, readEnvironmentVariable);
        parser.AddArgument(new Argument { OptionStrings = ["--length-mismatch"], Dest = "length_mismatch", Action = ArgumentAction.StoreTrue, Help = "Report data rows that are shorter or longer than the header row." });
        parser.AddArgument(new Argument { OptionStrings = ["--empty-columns"], Dest = "empty_columns", Action = ArgumentAction.StoreTrue, Help = "Report empty columns as errors." });
        parser.AddArgument(new Argument { OptionStrings = ["-a", "--enable-all-checks"], Dest = "enable_all_checks", Action = ArgumentAction.StoreTrue, Help = "Enable all error reporting." });
        parser.AddArgument(new Argument { OptionStrings = ["--omit-error-rows"], Dest = "omit_error_rows", Action = ArgumentAction.StoreTrue, Help = "Omit data rows that contain errors, from standard output." });
        parser.AddArgument(new Argument { OptionStrings = ["--label"], Dest = "label", Help = "Add a \"label\" column to standard error. Useful in automated workflows. Use \"-\" to default to the input filename." });
        parser.AddArgument(new Argument { OptionStrings = ["--header-normalize-space"], Dest = "header_normalize_space", Action = ArgumentAction.StoreTrue, Help = "Strip leading and trailing whitespace and replace sequences of whitespace characters by a single space in the header." });
        parser.AddArgument(new Argument { OptionStrings = ["--join-short-rows"], Dest = "join_short_rows", Action = ArgumentAction.StoreTrue, Help = "Merges short rows into a single row." });
        parser.AddArgument(new Argument { OptionStrings = ["--separator"], Dest = "separator", Default = "\n", Help = "The string with which to join short rows. Defaults to a newline." });
        parser.AddArgument(new Argument { OptionStrings = ["--fill-short-rows"], Dest = "fill_short_rows", Action = ArgumentAction.StoreTrue, Help = "Fill short rows with the missing cells." });
        parser.AddArgument(new Argument { OptionStrings = ["--fillvalue"], Dest = "fillvalue", Help = "The value with which to fill short rows. Defaults to none." });
        return parser;
    }

    /// <summary>The <c>argparser.error</c> checks of <c>main</c> (lines 50-64), in order.</summary>
    /// <param name="arguments">The parsed arguments.</param>
    /// <returns>The error message, or <see langword="null"/> when the arguments pass.</returns>
    public static string? FindArgumentError(CommonArguments arguments)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        string[] checksAndFixes = ["length_mismatch", "empty_columns", "enable_all_checks", "header_normalize_space", "join_short_rows", "fill_short_rows"];
        if (!checksAndFixes.Any(name => CommonArguments.IsTrue(arguments.GetAttribute(name))))
        {
            return NoChecksOrFixesMessage;
        }

        return CommonArguments.IsTrue(arguments.GetAttribute("join_short_rows")) && CommonArguments.IsTrue(arguments.GetAttribute("fill_short_rows"))
            ? JoinAndFillMessage
            : null;
    }

    /// <summary>The <c>RowChecker</c> keyword arguments <c>main</c> passes (lines 70-86): <c>-a</c> turns on both checks.</summary>
    /// <param name="arguments">The parsed arguments.</param>
    /// <returns>The options.</returns>
    public static RowCheckerOptions CreateRowCheckerOptions(CommonArguments arguments)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        bool all = IsSet(arguments, "enable_all_checks");
        return new RowCheckerOptions
        {
            LengthMismatch = all || IsSet(arguments, "length_mismatch"),
            EmptyColumns = all || IsSet(arguments, "empty_columns"),
            HeaderNormalizeSpace = IsSet(arguments, "header_normalize_space"),
            JoinShortRows = IsSet(arguments, "join_short_rows"),
            Separator = (string)arguments.GetAttribute("separator")!,
            FillShortRows = IsSet(arguments, "fill_short_rows"),
            FillValue = arguments.GetAttribute("fillvalue") as string,
            ZeroBased = IsSet(arguments, "zero_based"),
            OmitErrorRows = IsSet(arguments, "omit_error_rows"),
        };
    }

    private static bool IsSet(CommonArguments arguments, string name) => CommonArguments.IsTrue(arguments.GetAttribute(name));
}

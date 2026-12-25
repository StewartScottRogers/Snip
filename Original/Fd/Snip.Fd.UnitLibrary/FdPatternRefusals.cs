using Snip.Fd.Filters;
using Snip.Fd.Options;

namespace Snip.Fd;

/// <summary>What fd 10.5.2 says about a valid pattern that can match nothing, instead of searching.</summary>
internal static class FdPatternRefusals
{
    private const string OnlyHiddenFiles =
        "The pattern(s) seems to only match files with a leading dot, but hidden files are filtered by default. " +
        "Consider adding -H/--hidden to search hidden files as well or adjust your search pattern(s).";

    /// <summary>
    /// fd's error when a pattern is a path, which no file name matches: one with a '/' or, on Windows, one with a '\' that names a directory.
    /// fd looks at the <c>--and</c> patterns only when there is a pattern beside them, and at none with <c>-p</c>.
    /// </summary>
    /// <param name="options">The parsed command line.</param>
    /// <param name="workingDirectory">The full path a relative directory starts from.</param>
    /// <param name="isWindows">Whether '\' separates directories.</param>
    /// <returns>The text for standard error, or <see langword="null"/> when no pattern is a path.</returns>
    public static string? DescribePath(FdOptions options, string workingDirectory, bool isWindows)
    {
        if (options.FullPath || options.Pattern is not string first)
        {
            return null;
        }

        string? path = options.AndPatterns.Prepend(first).FirstOrDefault(pattern =>
            pattern.Contains('/') || (isWindows && pattern.Contains('\\') && Directory.Exists(Path.Combine(workingDirectory, pattern))));
        return path is null
            ? null
            : $"[fd error]: The search pattern '{path}' contains a path-separation character and will not lead to any search results.\n\n" +
              $"If you want to search for all files inside the '{path}' directory, use a match-all pattern:\n\n  fd . '{path}'\n\n" +
              $"Instead, if you want your pattern to match the full file path, use:\n\n  fd --full-path '{path}'\n";
    }

    /// <summary>fd's error, on Linux and macOS only, when a pattern matches only names that start with a dot and hidden entries are left out.</summary>
    /// <param name="options">The parsed command line.</param>
    /// <param name="isWindows">Whether to do as fd for Windows, which has no such error.</param>
    /// <exception cref="FormatException">There is such a pattern; the message is fd's.</exception>
    public static void RefuseOnlyHidden(FdOptions options, bool isWindows)
    {
        if (!isWindows && !options.Hidden && options.Patterns.Any(pattern => LeadingDotPattern.IsOne(pattern, options.Syntax)))
        {
            throw new FormatException(OnlyHiddenFiles);
        }
    }
}

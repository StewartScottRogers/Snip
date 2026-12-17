using System.Text.RegularExpressions;
using Snip.Command.Abstractions;
using Snip.Fd.Filters;
using Snip.Fd.Options;
using Snip.Fd.Output;
using Snip.Ignore;
using Snip.Walk;

namespace Snip.Fd;

/// <summary>Runs one parsed fd search: checks the search paths, walks them, filters each entry and prints the matches.</summary>
/// <param name="walkFileSystem">Where to walk.</param>
/// <param name="ignoreFileSystem">Where to read ignore files.</param>
/// <param name="inspector">Reads what the type and time filters need to know about an entry.</param>
/// <param name="clock">The clock a duration given to <c>--changed-within</c> or <c>--changed-before</c> counts back from.</param>
internal sealed class FdSearch(IWalkFileSystem walkFileSystem, IIgnoreFileSystem ignoreFileSystem, FdEntryInspector inspector, TimeProvider clock)
{
    /// <summary>fd's exit code for an error that stops the search.</summary>
    internal const int ErrorExitCode = 1;

    /// <summary>Runs the search.</summary>
    /// <param name="options">The parsed command line.</param>
    /// <param name="workingDirectory">The full path relative search paths start from.</param>
    /// <param name="invocation">Where results and errors go.</param>
    /// <returns>fd's exit code: 0 whether or not anything matched, 1 for an error.</returns>
    public async Task<int> RunAsync(FdOptions options, string workingDirectory, SnipInvocation invocation)
    {
        // fd checks the search paths first, then the time options, then the pattern.
        List<string> roots = FdSearchRoots.Resolve(options, workingDirectory, invocation.Error);
        if (roots.Count == 0)
        {
            invocation.Error.Write("[fd error]: No valid search paths given.\n");
            return ErrorExitCode;
        }

        EntryFilter filter;
        try
        {
            filter = FdFilterBuilder.Build(options, clock);
        }
        catch (FormatException exception)
        {
            invocation.Error.Write(DescribeError(options, exception));
            return ErrorExitCode;
        }

        FdResultFormatter formatter = new(new FdOutputSettings(Path.DirectorySeparatorChar, null, options.NullSeparator, false, null));
        FdResultVisitor visitor = new(filter, formatter, inspector, options.FileTypes.Count > 0, filter.Times.Count > 0, invocation.Output);
        DirectoryWalker walker = new(FdWalkOptions.From(options), walkFileSystem, ignoreFileSystem);
        await walker.WalkAsync(roots, workingDirectory, visitor, invocation.Cancellation).ConfigureAwait(false);
        return 0;
    }

    /// <summary>
    /// fd's text for an invalid time value or pattern: the regex crate's own for a regex error it maps,
    /// whether the translation to .NET's syntax or .NET itself found it, else <c>[fd error]: </c> and the message.
    /// </summary>
    private static string DescribeError(FdOptions options, FormatException exception)
    {
        string? regexText = exception switch
        {
            RegexSyntaxException syntax => FdRegexErrorText.Describe(options.Pattern!, syntax),
            RegexEngineException engine => FdRegexErrorText.Describe(options.Pattern!, engine.ParseError, engine.PatternOffset),
            _ => null,
        };
        return regexText ?? $"[fd error]: {exception.Message}\n";
    }
}

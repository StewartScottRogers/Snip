using Snip.Globset;
using Snip.Ignore;

namespace Snip.Ripgrep.Selecting;

/// <summary>
/// Words the problems found in ignore files as rg 16.0.0 does: one message for each explicit file, one for all the
/// directories above a search root, and one for each directory walked.
/// </summary>
/// <param name="messages">Where the messages go.</param>
/// <param name="isWindows">Whether paths and error numbers are Windows'.</param>
internal sealed class IgnoreErrorReport(RipgrepMessages messages, bool isWindows)
{
    private readonly HashSet<string> reportedAbove = new(StringComparer.Ordinal);
    private readonly Lock reporting = new();

    /// <summary>Reports the problems of the <c>--ignore-file</c> files, which leave the exit code as it is.</summary>
    /// <param name="errors">The problems, in order.</param>
    public void ReportExplicit(IReadOnlyList<IgnoreFileError> errors)
    {
        int start = 0;
        for (int end = 1; end <= errors.Count; end++)
        {
            if (end == errors.Count || StartsAnotherFile(errors[end - 1], errors[end]))
            {
                messages.ReportIgnoreFileProblem(Join(errors.Take(start..end), error => error.Path));
                start = end;
            }
        }
    }

    /// <summary>
    /// Reports the problems of the directories above a search root, which make the exit code 2. A file above several roots
    /// is reported for the first only, because ripgrep reads it once.
    /// </summary>
    /// <param name="errors">The problems, from the top.</param>
    public void ReportAbove(IReadOnlyList<IgnoreFileError> errors)
    {
        IReadOnlyList<IgnoreFileError> unreported;
        lock (reporting)
        {
            unreported = [.. errors.Where(error => !reportedAbove.Contains(error.Path))];
            reportedAbove.UnionWith(unreported.Select(error => error.Path));
        }

        if (unreported.Count > 0)
        {
            messages.ReportError(Join(unreported, error => Canonical(error.Path)));
        }
    }

    /// <summary>Reports the problems of one walked directory's own files, which leave the exit code as it is.</summary>
    /// <param name="errors">The problems.</param>
    /// <param name="fullPath">The directory's full path.</param>
    /// <param name="shownPath">The directory as rg names it.</param>
    public void ReportWalked(IReadOnlyList<IgnoreFileError> errors, string fullPath, string shownPath)
    {
        if (errors.Count > 0)
        {
            messages.ReportIgnoreFileProblem(Join(errors, error => Shown(error.Path, fullPath, shownPath)));
        }
    }

    private static bool StartsAnotherFile(IgnoreFileError previous, IgnoreFileError next) =>
        next.Path != previous.Path || (next.LineNumber ?? 0) <= (previous.LineNumber ?? 0);

    // rg joins "info/exclude" to the repository's path as one name, so its slash stays on Windows.
    private static string Shown(string path, string fullPath, string shownPath) =>
        Path.Join(shownPath, Path.GetRelativePath(fullPath, path).Replace("info" + Path.DirectorySeparatorChar + "exclude", "info/exclude", StringComparison.Ordinal));

    // Rust's canonical paths have Windows' long-path prefix.
    private string Canonical(string path)
    {
        if (!isWindows)
        {
            return path;
        }

        return path.StartsWith(@"\\", StringComparison.Ordinal) ? @"\\?\UNC\" + path[2..] : @"\\?\" + path;
    }

    private string Join(IEnumerable<IgnoreFileError> errors, Func<IgnoreFileError, string> pathOf) =>
        string.Join('\n', errors.Select(error => $"{pathOf(error)}: {Describe(error)}"));

    private string Describe(IgnoreFileError error)
    {
        if (error.LineNumber is not int line)
        {
            return FileSystemErrorText.Describe(error.Exception, isWindows);
        }

        string problem = error.Exception is GlobSyntaxException glob
            ? GlobErrorText.Format(error.Line!, glob)
            : "stream did not contain valid UTF-8";
        return $"line {line}: {problem}";
    }
}

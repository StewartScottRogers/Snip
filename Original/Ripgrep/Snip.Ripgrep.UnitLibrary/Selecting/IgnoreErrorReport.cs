using Snip.Globset;
using Snip.Ignore;

namespace Snip.Ripgrep.Selecting;

/// <summary>
/// Words the problems found in ignore files as rg 16.0.0 does: one message for each explicit file, one for all the
/// directories above a search root, and one for each directory walked.
/// </summary>
/// <param name="messages">Where the messages go.</param>
/// <param name="isWindows">Whether error numbers are Windows'.</param>
internal sealed class IgnoreErrorReport(RipgrepMessages messages, bool isWindows)
{
    /// <summary>Reports the problems of files that leave the exit code as it is: one <c>--ignore-file</c>, or those of one walked directory.</summary>
    /// <param name="errors">The problems, in order.</param>
    /// <param name="nameFile">Names a file as rg does.</param>
    public void Report(IReadOnlyList<IgnoreFileError> errors, Func<string, string> nameFile)
    {
        if (errors.Count > 0)
        {
            messages.ReportIgnoreFileProblems(Describe(errors, nameFile));
        }
    }

    /// <summary>Reports the problems of the directories above a search root, which make the exit code 2.</summary>
    /// <param name="errors">The problems, from the top.</param>
    /// <param name="nameFile">Names a file as rg does.</param>
    public void ReportAbove(IReadOnlyList<IgnoreFileError> errors, Func<string, string> nameFile)
    {
        if (errors.Count > 0)
        {
            messages.ReportErrorLines(Describe(errors, nameFile));
        }
    }

    /// <summary>Words problems, each on a line, as a message of several lines quotes them.</summary>
    /// <param name="errors">The problems.</param>
    /// <param name="nameFile">Names a file as rg does.</param>
    public string Describe(IEnumerable<IgnoreFileError> errors, Func<string, string> nameFile) =>
        string.Join('\n', errors.Select(error => messages.Quotable($"{nameFile(error.Path)}: {Describe(error)}")));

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

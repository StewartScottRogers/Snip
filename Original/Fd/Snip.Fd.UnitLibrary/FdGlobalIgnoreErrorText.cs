using Snip.Globset;
using Snip.Ignore;

namespace Snip.Fd;

/// <summary>
/// The line fd 10.5.2 prints, with or without <c>--show-errors</c>, about its own global ignore file, as measured:
/// <c>[fd error]: Malformed pattern in global ignore file. /home/u/.config/fd/ignore: line 2: error parsing glob 'a{': ...</c>.
/// </summary>
internal static class FdGlobalIgnoreErrorText
{
    /// <summary>Returns the line, with its line feed.</summary>
    /// <param name="errors">Every problem found in the file.</param>
    /// <param name="windows">Whether the error numbers are Windows' or Unix's.</param>
    /// <returns>The line; <see langword="null"/> when there is no problem, and when there are several, which fd keeps to itself.</returns>
    public static string? Line(IReadOnlyList<IgnoreFileError> errors, bool windows) =>
        errors is [IgnoreFileError only]
            ? FdWalkErrorText.ErrorLine($"Malformed pattern in global ignore file. {only.Path}: {Describe(only, windows)}.")
            : null;

    private static string Describe(IgnoreFileError error, bool windows)
    {
        if (error.LineNumber is not int line)
        {
            return FdWalkErrorText.SystemText(error.Exception, windows);
        }

        string problem = error.Exception is GlobSyntaxException glob
            ? $"error parsing glob '{error.Line}': {Describe(glob)}"
            : "stream did not contain valid UTF-8";
        return $"line {line}: {problem}";
    }

    // The rest of globset's errors do not occur here: fd reads an unclosed [ in an ignore file as itself, and groups may nest as deep as they like.
    private static string Describe(GlobSyntaxException glob) => glob.Error switch
    {
        GlobSyntaxError.InvalidRange => $"invalid range; '{glob.InvalidRange.GetValueOrDefault().Start}' > '{glob.InvalidRange.GetValueOrDefault().End}'",
        GlobSyntaxError.UnopenedAlternates => "unopened alternate group; missing '{' (maybe escape '}' with '[}]'?)",
        GlobSyntaxError.UnclosedAlternates => "unclosed alternate group; missing '}' (maybe escape '{' with '[{]'?)",
        _ => "dangling '\\'",
    };
}

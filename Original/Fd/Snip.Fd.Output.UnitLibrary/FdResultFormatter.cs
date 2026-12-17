namespace Snip.Fd.Output;

/// <summary>
/// Turns one search result into the exact text fd 10.5.2 prints for it, without colour: the path
/// (or the <c>--format</c> template), a trailing separator after a directory when no template is
/// given, and the newline or NUL terminator.
/// </summary>
/// <param name="settings">How results are printed.</param>
public sealed class FdResultFormatter(FdOutputSettings settings)
{
    /// <summary>Formats one result.</summary>
    /// <param name="path">The result's path as the walk produced it: the search path joined with the entry's relative path.</param>
    /// <param name="isDirectory">Whether the result is a directory.</param>
    /// <returns>The text fd prints for the result, terminator included.</returns>
    public string FormatResult(string path, bool isDirectory)
    {
        ArgumentNullException.ThrowIfNull(path);
        string shown = settings.StripCurrentDirectoryPrefix
            ? FdPathText.StripCurrentDirectory(path, settings.NativeSeparator)
            : path;
        string body = settings.Format is null
            ? FormatPath(shown, isDirectory)
            : settings.Format.Render(shown, settings.NativeSeparator, settings.PathSeparator);
        return body + (settings.NullSeparator ? "\0" : "\n");
    }

    private string FormatPath(string path, bool isDirectory)
    {
        string printed = FdPathText.ReplaceSeparator(path, settings.NativeSeparator, settings.PathSeparator);
        return isDirectory ? printed + (settings.PathSeparator ?? settings.NativeSeparator.ToString()) : printed;
    }
}

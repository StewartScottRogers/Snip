using System.Globalization;
using Snip.Eza.Render.Names;

namespace Snip.Eza.Listing;

/// <summary>
/// Reports on standard error the directories a listing or recursion cannot read, as eza 0.23.5 does without <c>-T</c>; the
/// exit code stays 0. Measured on Linux and Windows: a directory the user may not read is reported where its listing would
/// stand, always with the code 13, and again in a closing block once the directories listed beside it are done: the FILE
/// arguments together, or the directories below one directory under <c>-R</c>. Any other failure, such as a directory removed
/// since its parent was read, is one line and joins no block. The block's heading is Snip's own (ADR-0275).
/// </summary>
/// <param name="error">Standard error.</param>
/// <param name="windows">Whether the error numbers are Windows' or Unix's.</param>
/// <param name="errorIsTerminal">Whether standard error is a terminal, where a path's control characters are written as escapes (ADR-0415).</param>
internal sealed class EzaReadFailures(TextWriter error, bool windows, bool errorIsTerminal = false)
{
    /// <summary>The depth to leave to when the listing ends: above the arguments, whose depth is 0.</summary>
    public const int AboveArguments = -1;

    private readonly Stack<(int Depth, List<string> Paths)> denied = new();

    /// <summary>Reports a directory that could not be read.</summary>
    /// <param name="path">The directory's path, as the listing reached it; it is not quoted.</param>
    /// <param name="depth">Its depth: 0 for a FILE argument.</param>
    /// <param name="failure">Why it could not be read.</param>
    public void Report(string path, int depth, Exception failure)
    {
        string text = EzaPathText.Shown(path, windows);
        string shown = errorIsTerminal ? ControlCharacters.Escape(text, true) : text;
        if (failure is not UnauthorizedAccessException)
        {
            error.Write($"{shown}: {EzaFileError.Describe(failure, windows)}\n");
            return;
        }

        error.Write($"Permission denied: {shown} - code: 13\n");
        if (denied.Count == 0 || denied.Peek().Depth != depth)
        {
            denied.Push((depth, []));
        }

        denied.Peek().Paths.Add(shown);
    }

    /// <summary>Writes the closing blocks of the directories below a depth, the deepest first.</summary>
    /// <param name="depth">The depth the listing goes on at, or <see cref="AboveArguments"/> at its end.</param>
    public void LeaveTo(int depth)
    {
        while (denied.Count > 0 && denied.Peek().Depth > depth)
        {
            List<string> paths = denied.Pop().Paths;
            error.Write(string.Create(CultureInfo.InvariantCulture, $"\nNo permission to list these ({paths.Count}):\n"));
            error.Write(string.Concat(paths.Select(path => $"  {path}\n")));
        }
    }
}

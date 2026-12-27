namespace Snip.UnixPaths;

/// <summary>
/// Refuses, on Linux and macOS, a command that opens its files by text when an argument or the working folder is not UTF-8: .NET would
/// take U+FFFD for the byte and open another file (ADR-0468). The <c>snip</c> executable, the .NET API and the MCP server all ask here
/// (ADR-0491).
/// </summary>
public static class UnreadableNameRefusal
{
    // duff reads directories and opens files by their bytes and leaves out, with a warning of its own, what it cannot vouch for (ADR-0447).
    private const string LeavesOutForItself = "duplicates";

    // These open by their bytes the paths they are given and the working directory, and say themselves what else they cannot read
    // (ADR-0423, ADR-0454, ADR-0473).
    private static readonly string[] CommandsReadingByBytes = ["disk", "find", "list", "search"];

    /// <summary>Gives why a command is refused, or <see langword="null"/> when it may run.</summary>
    /// <param name="command">The name of one of Snip's commands, such as <c>view</c>.</param>
    /// <param name="arguments">The arguments after it, a byte that is not UTF-8 held as <see cref="PathBytes"/> holds it.</param>
    /// <param name="windows">Whether the process runs on Windows, whose names are text.</param>
    /// <param name="workingDirectory">Gives the working directory's path by its bytes.</param>
    /// <returns>The line for standard error.</returns>
    public static string? Of(string command, IReadOnlyList<string> arguments, bool windows, Func<string> workingDirectory)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        return windows || OpensByBytes(command) ? null : RefusalOfText(command, arguments, workingDirectory);
    }

    private static bool OpensByBytes(string command) => command == LeavesOutForItself || CommandsReadingByBytes.Contains(command);

    // For a command that opens every file through .NET, which takes text.
    private static string? RefusalOfText(string command, IReadOnlyList<string> arguments, Func<string> workingDirectory)
    {
        int number = arguments.TakeWhile(argument => !PathBytes.HasByteOutsideUtf8(argument)).Count() + 1;
        if (number <= arguments.Count)
        {
            return $"snip {command}: argument {number} after '{command}' is not UTF-8, so the file whose name holds U+FFFD in its place could be taken for it; nothing was done.";
        }

        return UnreadableWorkingDirectory.IsNotUtf8(workingDirectory)
            ? $"snip {command}: the working folder's path is not UTF-8, so the files of another folder could be taken for those in it; nothing was done."
            : null;
    }
}

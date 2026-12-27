using Snip.Command.Abstractions;
using Snip.Composition;
using Snip.UnixPaths;

namespace Snip.Console;

/// <summary>
/// Refuses, before a command runs, what it would take for another file on Linux and macOS: an argument or a working directory that is not
/// UTF-8, which .NET reads with U+FFFD, a character a name can hold too (ADR-0468).
/// </summary>
internal static class UnreadableNames
{
    // duff reads directories and opens files by their bytes and leaves out, with a warning of its own, what it cannot vouch for (ADR-0447).
    private const string LeavesOutForItself = "duplicates";

    // These open by their bytes the paths they are given and the working directory, and say themselves what else they cannot read
    // (ADR-0423, ADR-0454, ADR-0473).
    private static readonly string[] CommandsReadingByBytes = ["disk", "find", "list", "search"];

    /// <summary>Gives why a command line of the running process is refused, or <see langword="null"/> when its command may run.</summary>
    /// <param name="args">The arguments of <c>snip</c>.</param>
    /// <returns>The line for standard error.</returns>
    public static string? RefusalInThisProcess(string[] args) =>
        Refusal(args, CommandCatalogue.All, OperatingSystem.IsWindows(), ProcessArguments.WithBytesKept, PathFiles.WorkingDirectory);

    /// <summary>Gives why a command line is refused, or <see langword="null"/> when its command may run.</summary>
    /// <param name="args">The arguments of <c>snip</c>.</param>
    /// <param name="commands">Every command.</param>
    /// <param name="windows">Whether the process runs on Windows, whose names are text.</param>
    /// <param name="keepBytes">Reads a command's arguments again by their bytes, as <see cref="ProcessArguments.WithBytesKept(IReadOnlyList{string})"/> does.</param>
    /// <param name="workingDirectory">Gives the working directory's path by its bytes.</param>
    /// <returns>The line for standard error.</returns>
    public static string? Refusal(
        string[] args,
        IReadOnlyList<ISnipCommand> commands,
        bool windows,
        Func<IReadOnlyList<string>, IReadOnlyList<string>> keepBytes,
        Func<string> workingDirectory) =>
        !windows && CheckedCommandOf(args, commands) is string name ? RefusalOfArguments(name, args[1..], keepBytes, workingDirectory) : null;

    private static string? CheckedCommandOf(string[] args, IReadOnlyList<ISnipCommand> commands) =>
        args is [string name, ..] && name != LeavesOutForItself && commands.Any(command => command.Name == name) ? name : null;

    private static string? RefusalOfArguments(
        string name, string[] arguments, Func<IReadOnlyList<string>, IReadOnlyList<string>> keepBytes, Func<string> workingDirectory)
    {
        IReadOnlyList<string> byBytes = keepBytes(arguments);
        if (MayHideBytes(arguments, byBytes))
        {
            return $"snip {name}: an argument holds U+FFFD and the bytes of the command line cannot be read to tell whether it is really there; nothing was done.";
        }

        return CommandsReadingByBytes.Contains(name) ? null : RefusalOfText(name, byBytes, workingDirectory);
    }

    // The arguments as they came back unread: a U+FFFD among them may stand for any byte.
    private static bool MayHideBytes(string[] arguments, IReadOnlyList<string> byBytes) =>
        ReferenceEquals(byBytes, arguments) && arguments.Any(argument => argument.Contains('\uFFFD', StringComparison.Ordinal));

    // For a command that opens every file through .NET, which takes text.
    private static string? RefusalOfText(string name, IReadOnlyList<string> byBytes, Func<string> workingDirectory)
    {
        int number = byBytes.TakeWhile(argument => !PathBytes.HasByteOutsideUtf8(argument)).Count() + 1;
        if (number <= byBytes.Count)
        {
            return $"snip {name}: argument {number} after '{name}' is not UTF-8, so the file whose name holds U+FFFD in its place could be taken for it; nothing was done.";
        }

        return UnreadableWorkingDirectory.IsNotUtf8(workingDirectory)
            ? $"snip {name}: the working folder's path is not UTF-8, so the files of another folder could be taken for those in it; nothing was done."
            : null;
    }
}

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
    // duff says itself what it leaves out, also for an argument whose bytes cannot be read (ADR-0447).
    private const string LeavesOutForItself = "duplicates";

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

        return UnreadableNameRefusal.Of(name, byBytes, windows: false, workingDirectory);
    }

    // The arguments as they came back unread: a U+FFFD among them may stand for any byte.
    private static bool MayHideBytes(string[] arguments, IReadOnlyList<string> byBytes) =>
        ReferenceEquals(byBytes, arguments) && arguments.Any(argument => argument.Contains('\uFFFD', StringComparison.Ordinal));
}

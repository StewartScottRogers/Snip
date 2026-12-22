using Snip.StandardStreams;

namespace Snip.Console;

/// <summary>
/// How a <c>snip</c> command ends once the program that read its output has gone, as <c>head -1</c> has: with its upstream's exit
/// code and message, each measured on the pinned upstream (ADR-0184). <c>snip search</c> ends by itself.
/// </summary>
internal static class ClosedOutputPipe
{
    /// <summary>What a shell reports for a program that SIGPIPE ended: 128 and the signal's number.</summary>
    internal const int EndedBySigpipe = 141;

    /// <summary>Whether <paramref name="failure"/> comes from writing to the closed pipe, on one thread or several.</summary>
    /// <param name="failure">What ended the command.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    public static bool IsCauseOf(Exception failure) => failure switch
    {
        OutputPipeClosedException => true,
        AggregateException several => several.InnerExceptions.Any(IsCauseOf),
        _ => failure.InnerException is Exception inner && IsCauseOf(inner),
    };

    /// <summary>Ends a command as its upstream ends.</summary>
    /// <param name="command">The first argument, the command's name.</param>
    /// <param name="isWindows">Whether this is Windows, which has no SIGPIPE.</param>
    /// <param name="error">Standard error.</param>
    /// <returns>The exit code.</returns>
    public static int End(string? command, bool isWindows, TextWriter error)
    {
        if (isWindows && MessageOnWindows(command) is string message)
        {
            error.Write(message);
        }

        return isWindows ? ExitCodeOnWindows(command) : ExitCodeOnUnix(command);
    }

    private static string? MessageOnWindows(string? command) => command switch
    {
        "json" => "jq: error: writing output failed: Invalid argument\n",
        "data" => "mlr: write /dev/stdout: The pipe is being closed.\n",
        _ => null,
    };

    private static int ExitCodeOnWindows(string? command) => command switch
    {
        "find" or "data" => 1,
        "json" => 2,
        _ => 0,
    };

    // fd and bat are Rust programs that look for the closed pipe. The others leave SIGPIPE to end them.
    private static int ExitCodeOnUnix(string? command) => command switch
    {
        "find" => 1,
        "json" or "data" or "list" or "disk" or "fuzzy" or "duplicates" or "csv" => EndedBySigpipe,
        _ => 0,
    };
}

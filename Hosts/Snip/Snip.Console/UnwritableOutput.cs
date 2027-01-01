using Snip.Command.Abstractions;
using Snip.StandardStreams;

namespace Snip.Console;

/// <summary>
/// What a command line ends with when standard output cannot be written: the pinned upstream's words on standard error and its
/// exit code, as measured with standard output on <c>/dev/full</c> (ADR-0598).
/// </summary>
/// <param name="ExitCode">The exit code.</param>
/// <param name="Message">What standard error gets; empty where the upstream says nothing.</param>
internal sealed record UnwritableOutput(int ExitCode, string Message)
{
    private static readonly UnwritableOutput Silent = new(0, string.Empty);

    private static readonly Dictionary<string, Func<string[], OutputWriteFailedException, UnwritableOutput>> ByCommand = new(StringComparer.Ordinal)
    {
        ["find"] = (_, _) => new(1, string.Empty),
        ["search"] = (_, failure) => new(2, $"rg: {Rust(failure)}\n"),
        ["fuzzy"] = (_, _) => Silent,
        ["duplicates"] = (_, _) => Silent,
        ["disk"] = Disk,
        ["list"] = (_, _) => Silent,
        ["view"] = (_, failure) => new(1, $"\u001b[31m[bat error]\u001b[0m: {Rust(failure)}\n"),
        ["csv"] = (_, failure) => new(120, $"Exception ignored while flushing sys.stdout:\nOSError: [Errno {failure.HResult}] {failure.Message}\n"),
        ["json"] = (_, failure) => new(2, $"jq: error: writing output failed: {failure.Message}\n"),
        ["data"] = (_, failure) => new(1, $"mlr: write /dev/stdout: {Go(failure)}\n"),
        ["diff"] = (_, failure) => new(SnipExitCodes.UsageError, $"diff: standard output: {failure.Message}\n"),
    };

    /// <summary>Gives what a command line ends with.</summary>
    /// <param name="args">The command-line arguments.</param>
    /// <param name="failure">Why standard output could not be written.</param>
    /// <returns>The exit code and message of the command's upstream, or <c>snip</c>'s own for its own options.</returns>
    public static UnwritableOutput For(string[] args, OutputWriteFailedException failure) =>
        args.Length > 0 && ByCommand.TryGetValue(args[0], out Func<string[], OutputWriteFailedException, UnwritableOutput>? answer)
            ? answer(args, failure)
            : new(SnipExitCodes.UsageError, $"snip: standard output: {failure.Message}\n");

    // gdu complains only of an export to standard output, -o-; its report ends quietly.
    private static UnwritableOutput Disk(string[] args, OutputWriteFailedException failure) =>
        args.Any(argument => argument is "-o" or "-o-" || argument.StartsWith("--output-file", StringComparison.Ordinal))
            ? new(1, $"Error: scanning dir: write /dev/stdout: {Go(failure)}\n")
            : Silent;

    // As Rust prints a system error.
    private static string Rust(OutputWriteFailedException failure) => $"{failure.Message} (os error {failure.HResult})";

    // Go's words for a system error are the system's, begun in lower case.
    private static string Go(OutputWriteFailedException failure) =>
        failure.Message.Length == 0 ? string.Empty : char.ToLowerInvariant(failure.Message[0]) + failure.Message[1..];
}

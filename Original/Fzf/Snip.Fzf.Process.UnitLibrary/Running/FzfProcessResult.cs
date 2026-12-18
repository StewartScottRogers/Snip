using System.Text;

namespace Snip.Fzf.Process.Running;

/// <summary>How a child process ended.</summary>
/// <param name="ExitCode">The child's exit code; <c>-1</c> when it could not be started.</param>
/// <param name="StandardOutput">The captured standard output; empty unless it was captured.</param>
/// <param name="StandardError">The captured standard error; empty unless it was captured.</param>
public sealed record FzfProcessResult(int ExitCode, ReadOnlyMemory<byte> StandardOutput, ReadOnlyMemory<byte> StandardError)
{
    /// <summary>Why the child could not be started (the program was not found, say), or <see langword="null"/> when it ran.</summary>
    public string? StartFailure { get; init; }

    /// <summary>Whether the child started and exited with code 0, which is what Go's <c>cmd.Run</c> reports as no error.</summary>
    public bool Succeeded => StartFailure is null && ExitCode == 0;

    /// <summary>The captured standard output decoded as UTF-8, as fzf reads a command's output.</summary>
    public string StandardOutputText => Encoding.UTF8.GetString(StandardOutput.Span);

    /// <summary>A child that ran and exited with <paramref name="exitCode"/>, writing <paramref name="standardOutput"/>.</summary>
    /// <param name="exitCode">The exit code.</param>
    /// <param name="standardOutput">The standard output, encoded as UTF-8.</param>
    /// <returns>The result.</returns>
    public static FzfProcessResult Exited(int exitCode, string standardOutput = "") =>
        new(exitCode, Encoding.UTF8.GetBytes(standardOutput), ReadOnlyMemory<byte>.Empty);

    /// <summary>A child that could not be started.</summary>
    /// <param name="reason">Why, as the operating system put it.</param>
    /// <returns>The result.</returns>
    public static FzfProcessResult NotStarted(string reason) =>
        new(-1, ReadOnlyMemory<byte>.Empty, ReadOnlyMemory<byte>.Empty) { StartFailure = reason };
}

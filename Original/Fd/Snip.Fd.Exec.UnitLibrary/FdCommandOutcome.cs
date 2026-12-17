namespace Snip.Fd.Exec;

/// <summary>How one run of a command ended, as a launcher reports it.</summary>
/// <param name="Kind">Whether the command ran, was not found, or failed to start.</param>
/// <param name="ExitCode">The command's exit code when it ran; otherwise 0.</param>
/// <param name="ErrorMessage">The operating system's message when it failed to start; otherwise empty.</param>
public sealed record FdCommandOutcome(FdCommandOutcomeKind Kind, int ExitCode, string ErrorMessage)
{
    /// <summary>Whether the command ran and exited with 0.</summary>
    public bool Succeeded => Kind == FdCommandOutcomeKind.Exited && ExitCode == 0;

    /// <summary>The command ran and exited with <paramref name="exitCode"/>.</summary>
    /// <param name="exitCode">The command's exit code.</param>
    /// <returns>The outcome.</returns>
    public static FdCommandOutcome Exited(int exitCode) => new(FdCommandOutcomeKind.Exited, exitCode, string.Empty);

    /// <summary>The program could not be found.</summary>
    /// <returns>The outcome.</returns>
    public static FdCommandOutcome ProgramNotFound() => new(FdCommandOutcomeKind.ProgramNotFound, 0, string.Empty);

    /// <summary>The program could not be started, for the reason <paramref name="errorMessage"/> gives.</summary>
    /// <param name="errorMessage">The operating system's message.</param>
    /// <returns>The outcome.</returns>
    public static FdCommandOutcome LaunchFailed(string errorMessage) => new(FdCommandOutcomeKind.LaunchFailed, 0, errorMessage);
}

namespace Snip.Fd.Exec;

/// <summary>
/// Starts one command and waits for it to end: the seam between fd's exec rules and real
/// processes, so units never start one. The launcher owns the command's output.
/// </summary>
public interface IFdCommandLauncher
{
    /// <summary>Runs <paramref name="commandLine"/> and reports how it ended.</summary>
    /// <param name="commandLine">The program, then its arguments.</param>
    /// <param name="cancellationToken">Stops waiting for the command.</param>
    /// <returns>How the command ended.</returns>
    Task<FdCommandOutcome> LaunchAsync(IReadOnlyList<string> commandLine, CancellationToken cancellationToken);
}

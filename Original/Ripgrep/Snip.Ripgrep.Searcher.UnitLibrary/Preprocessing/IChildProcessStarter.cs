namespace Snip.Ripgrep.Searcher.Preprocessing;

/// <summary>Starts child processes: the seam between the preprocessing logic and the operating system.</summary>
public interface IChildProcessStarter
{
    /// <summary>Starts <paramref name="command"/> with its standard output and standard error captured.</summary>
    /// <param name="command">The command.</param>
    /// <returns>The running process.</returns>
    /// <exception cref="ChildProcessStartException">The process could not start.</exception>
    IChildProcess Start(ChildProcessCommand command);
}

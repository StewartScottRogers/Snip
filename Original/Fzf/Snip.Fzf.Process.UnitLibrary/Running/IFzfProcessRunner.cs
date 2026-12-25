namespace Snip.Fzf.Process.Running;

/// <summary>
/// Runs the child processes fzf starts: previews, <c>execute</c>, <c>become</c>, <c>reload</c>,
/// <c>transform</c> and <c>FZF_DEFAULT_COMMAND</c>. Units use <see cref="ScriptedProcessRunner"/>;
/// the finder uses <see cref="SystemProcessRunner"/>.
/// </summary>
public interface IFzfProcessRunner
{
    /// <summary>
    /// Starts <paramref name="request"/>'s command, feeds and collects its streams as it asks, and
    /// waits for it to exit. Cancelling kills the child and the processes it started, as far as
    /// <see cref="SystemProcessRunner"/> says, and throws <see cref="OperationCanceledException"/>. A call cancelled before it
    /// returns never gives a result, also when the child had already ended by itself or its reader failed.
    /// </summary>
    /// <param name="request">What to run and how.</param>
    /// <param name="cancellationToken">Kills the child when cancelled.</param>
    /// <returns>How the child ended.</returns>
    Task<FzfProcessResult> RunAsync(FzfProcessRequest request, CancellationToken cancellationToken);
}

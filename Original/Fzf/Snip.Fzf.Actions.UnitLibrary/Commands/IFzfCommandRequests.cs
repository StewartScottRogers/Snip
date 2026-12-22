namespace Snip.Fzf.Actions.Commands;

/// <summary>
/// Takes the requests of the actions that run a shell command. The finder runs each command through its shell with the
/// <c>FZF_*</c> variables, which it reads from its state when the request is made (for <see cref="Reload"/>, at the end
/// of the round).
/// </summary>
public interface IFzfCommandRequests
{
    /// <summary>Runs a command and waits for it to end; its exit code is ignored.</summary>
    /// <param name="request">The command, and whether it gets the terminal.</param>
    /// <param name="cancellationToken">Cancels the command.</param>
    /// <returns>A task that completes when the command has ended and the screen is drawn again.</returns>
    ValueTask ExecuteAsync(FzfExecuteRequest request, CancellationToken cancellationToken);

    /// <summary>Ends the finder and runs a command in its place, with the finder's own standard output and standard error; the finder exits with its exit code.</summary>
    /// <param name="request">The command, and the query to append to <c>--history</c>.</param>
    void RequestBecome(FzfBecomeRequest request);

    /// <summary>
    /// Reads the candidates from a command once the round's actions are done. A later request of the same round
    /// replaces this one, and a round that ends the finder runs neither; the finder disposes the command either way.
    /// </summary>
    /// <param name="request">The command, and whether the old items stay until it ends.</param>
    void Reload(FzfReloadRequest request);

    /// <summary>Stops showing <c>[Command failed: ...]</c> for the last candidate command, from the next time the info line is drawn.</summary>
    void ForgetFailedReload();
}

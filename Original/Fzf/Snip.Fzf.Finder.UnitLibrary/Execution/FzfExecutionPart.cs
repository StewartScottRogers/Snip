using Snip.Fzf.Actions.Commands;
using Snip.Fzf.Finder.Execution;
using Snip.Fzf.Finder.Loop;

[assembly: FzfFinderPart<FzfExecutionPart>]

namespace Snip.Fzf.Finder.Execution;

/// <summary>Runs the commands of <c>execute</c>, <c>execute-silent</c>, <c>become</c>, <c>reload</c> and <c>reload-sync</c>, also as the first candidates when bound to <c>start</c>.</summary>
internal sealed class FzfExecutionPart : FzfFinderPart, IFzfCommandRequests
{
    private FzfFinderSession session = null!;
    private FzfWaitedCommand waited = null!;
    private FzfBecomeCommand become = null!;
    private FzfReloads reloads = null!;

    /// <inheritdoc/>
    public override void Attach(FzfFinderSession session)
    {
        this.session = session;
        FzfShellCommands commands = new(session);
        waited = new FzfWaitedCommand(session, commands);
        become = new FzfBecomeCommand(session, commands);
        reloads = new FzfReloads(session, commands);
        session.Services.Provide<IFzfCommandRequests>(this);
        if (session.StartCommand is string startCommand)
        {
            session.OpenCandidatesAsync = cancellationToken => reloads.OpenStartCommandAsync(startCommand, cancellationToken);
        }
    }

    /// <inheritdoc/>
    public ValueTask ExecuteAsync(FzfExecuteRequest request, CancellationToken cancellationToken) => waited.RunAsync(request, cancellationToken);

    /// <inheritdoc/>
    public void RequestBecome(FzfBecomeRequest request) => become.Request(request);

    /// <inheritdoc/>
    public void Reload(FzfReloadRequest request) => reloads.Request(request);

    /// <inheritdoc/>
    public void ForgetFailedReload() => session.Candidates.ForgetFailedCommand();

    /// <inheritdoc/>
    public override ValueTask AfterRoundAsync(CancellationToken cancellationToken) => reloads.StartRequestedAsync(cancellationToken);

    /// <inheritdoc/>
    public override ValueTask StopAsync() => reloads.StopAsync();
}

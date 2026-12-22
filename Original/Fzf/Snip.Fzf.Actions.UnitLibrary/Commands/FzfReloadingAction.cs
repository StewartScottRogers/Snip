using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Process.Templates;
using Snip.Fzf.Session.Selection;

namespace Snip.Fzf.Actions.Commands;

/// <summary>
/// <c>reload</c> or <c>reload-sync</c>: asks for a new list of candidates and notes the <c>--id-nth</c> key the cursor
/// follows into it. Even a command that is not runnable ends the last failure's message (measured).
/// </summary>
/// <param name="name">The action's <c>--bind</c> name.</param>
/// <param name="isSync">Whether the old items stay until the command ends.</param>
internal abstract class FzfReloadingAction(string name, bool isSync) : FzfCommandAction(name)
{
    /// <inheritdoc/>
    protected override ValueTask<FzfActionResult> RequestAsync(FzfActionContext context, FzfExpandedCommand command, CancellationToken cancellationToken)
    {
        IFzfCommandRequests requests = context.Get<IFzfCommandRequests>();
        requests.ForgetFailedReload();
        if (command.IsRunnable)
        {
            requests.Reload(new FzfReloadRequest(command, isSync));
            context.Get<FzfSelection>().BeginReload(isSync);
        }
        else
        {
            command.Dispose();
        }

        return ValueTask.FromResult(FzfActionResult.Continue);
    }
}

using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Process.Templates;

namespace Snip.Fzf.Actions.Commands;

/// <summary><c>become(CMD)</c>: ends the finder and runs a command in its place, so no later action runs; a command that is not runnable leaves the list going on (measured).</summary>
internal sealed class FzfBecomeAction() : FzfCommandAction("become")
{
    /// <inheritdoc/>
    protected override ValueTask<FzfActionResult> RequestAsync(FzfActionContext context, FzfExpandedCommand command, CancellationToken cancellationToken)
    {
        if (!command.IsRunnable)
        {
            command.Dispose();
            return ValueTask.FromResult(FzfActionResult.Continue);
        }

        // Not disposed: the command reads its temporary files after the finder has gone.
        string query = context.Get<IFzfPlaceholderState>().Query;
        context.Get<IFzfCommandRequests>().RequestBecome(new FzfBecomeRequest(command.Command, query));
        return ValueTask.FromResult(FzfActionResult.Stop);
    }
}

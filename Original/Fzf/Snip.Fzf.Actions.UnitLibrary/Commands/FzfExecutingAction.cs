using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Process.Templates;

namespace Snip.Fzf.Actions.Commands;

/// <summary>One of the <c>execute</c> actions: it waits for the command, then deletes the command's temporary files.</summary>
/// <param name="name">The action's <c>--bind</c> name.</param>
/// <param name="isSilent">Whether the command runs without the terminal.</param>
/// <param name="forcePlus">Whether every item placeholder reads the marked items.</param>
internal abstract class FzfExecutingAction(string name, bool isSilent, bool forcePlus) : FzfCommandAction(name, forcePlus)
{
    /// <inheritdoc/>
    protected override async ValueTask<FzfActionResult> RequestAsync(FzfActionContext context, FzfExpandedCommand command, CancellationToken cancellationToken)
    {
        using (command)
        {
            if (command.IsRunnable)
            {
                await context.Get<IFzfCommandRequests>().ExecuteAsync(new FzfExecuteRequest(command.Command, isSilent), cancellationToken);
            }
        }

        return FzfActionResult.Continue;
    }
}

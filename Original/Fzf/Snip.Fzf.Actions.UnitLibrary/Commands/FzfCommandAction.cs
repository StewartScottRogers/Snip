using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;
using Snip.Fzf.Process.Templates;

namespace Snip.Fzf.Actions.Commands;

/// <summary>An action whose argument is a command template: it replaces the placeholders and asks the finder to run the result.</summary>
/// <param name="name">The action's <c>--bind</c> name.</param>
/// <param name="forcePlus">Whether every item placeholder reads the marked items, as if written with <c>+</c>.</param>
internal abstract class FzfCommandAction(string name, bool forcePlus = false) : IFzfAction
{
    /// <inheritdoc/>
    public string Name { get; } = name;

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(action);
        FzfExpandedCommand command = context.Get<FzfPlaceholderExpander>().Expand(action.Argument!, forcePlus, context.Get<IFzfPlaceholderState>());
        return RequestAsync(context, command, cancellationToken);
    }

    /// <summary>Asks the finder to run <paramref name="command"/>, unless it is not runnable, and sees to its temporary files.</summary>
    /// <param name="context">The finder's services.</param>
    /// <param name="command">The command; not runnable when nothing matches and it reads only the current item.</param>
    /// <param name="cancellationToken">Cancels the command.</param>
    /// <returns>Whether the rest of the action list runs.</returns>
    protected abstract ValueTask<FzfActionResult> RequestAsync(FzfActionContext context, FzfExpandedCommand command, CancellationToken cancellationToken);
}

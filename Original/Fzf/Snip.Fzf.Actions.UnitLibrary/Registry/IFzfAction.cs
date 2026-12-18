using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Registry;

/// <summary>
/// One fzf action, such as <c>up</c>, <c>kill-line</c> or <c>reload</c>: what a key, event or timer bound to it
/// does. Each action is one file in its group's folder, added to the registry by its <see cref="IFzfActionGroup"/>.
/// </summary>
public interface IFzfAction
{
    /// <summary>The action's name as <c>--bind</c> writes it, in lower case: <c>up</c>, <c>kill-line</c>, <c>reload</c>.</summary>
    string Name { get; }

    /// <summary>Does the action once.</summary>
    /// <param name="context">The finder's services; an action asks it for the ones it needs with <see cref="FzfActionContext.Get{TService}"/>.</param>
    /// <param name="action">The action as bound, with its argument and how the argument was written.</param>
    /// <param name="cancellationToken">Cancels a long-running action such as <c>execute</c>.</param>
    /// <returns>Whether the rest of the action list runs.</returns>
    ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken);
}

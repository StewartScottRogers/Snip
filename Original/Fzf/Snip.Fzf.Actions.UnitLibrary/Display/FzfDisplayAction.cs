using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Display;

/// <summary>An action of the display group: it changes one of the finder's display services at once and lets the list go on.</summary>
/// <typeparam name="TService">The service it changes.</typeparam>
/// <param name="name">The action's <c>--bind</c> name.</param>
internal abstract class FzfDisplayAction<TService>(string name) : IFzfAction
    where TService : class
{
    /// <inheritdoc/>
    public string Name { get; } = name;

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(action);
        Change(context.Get<TService>());
        return ValueTask.FromResult(FzfActionResult.Continue);
    }

    /// <summary>Makes the action's change.</summary>
    /// <param name="service">The service.</param>
    protected abstract void Change(TService service);
}

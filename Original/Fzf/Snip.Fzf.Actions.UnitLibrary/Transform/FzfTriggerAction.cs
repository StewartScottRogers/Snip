using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Transform;

/// <summary>
/// fzf's <c>trigger(KEYS)</c>: runs what each key or event is bound to, in order. A list that is empty or names an
/// unknown key runs nothing at all (measured: <c>trigger(nope,f2)</c> does not run <c>f2</c>).
/// A triggered action that ends the finder also ends the list the <c>trigger</c> is in.
/// </summary>
internal sealed class FzfTriggerAction : IFzfAction
{
    /// <inheritdoc/>
    public string Name => "trigger";

    /// <inheritdoc/>
    public async ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        IReadOnlyList<FzfBindingTrigger> triggers;
        try
        {
            triggers = FzfKeyList.Parse(action.Argument ?? string.Empty);
        }
        catch (FormatException)
        {
            return FzfActionResult.Continue;
        }

        return await context.Get<FzfActionDispatcher>().TriggerAsync(triggers, cancellationToken);
    }
}

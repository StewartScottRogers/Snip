using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Binding;

/// <summary><c>rebind(KEYS)</c>: the keys and events run again what they ran when the finder started, defaults included (measured).</summary>
internal sealed class FzfRebindAction() : FzfKeyBindingAction("rebind")
{
    /// <inheritdoc/>
    protected override void Change(FzfKeymap keymap, IEnumerable<FzfBindingTrigger> triggers) => keymap.Rebind(triggers);
}

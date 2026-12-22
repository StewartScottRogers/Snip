using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Binding;

/// <summary><c>unbind(KEYS)</c>: the keys and events stop running anything; an unbound character key types itself (measured).</summary>
internal sealed class FzfUnbindAction() : FzfKeyBindingAction("unbind")
{
    /// <inheritdoc/>
    protected override void Change(FzfKeymap keymap, IEnumerable<FzfBindingTrigger> triggers) => keymap.Unbind(triggers);
}

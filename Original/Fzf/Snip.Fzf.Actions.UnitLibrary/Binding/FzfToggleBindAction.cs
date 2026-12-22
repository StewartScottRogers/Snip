using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Binding;

/// <summary><c>toggle-bind(KEYS)</c>: unbinds each key or event that is bound and rebinds each that is not.</summary>
internal sealed class FzfToggleBindAction() : FzfKeyBindingAction("toggle-bind")
{
    /// <inheritdoc/>
    protected override void Change(FzfKeymap keymap, IEnumerable<FzfBindingTrigger> triggers) => keymap.ToggleBind(triggers);
}

using Snip.Fzf.Actions.Registry;

namespace Snip.Fzf.Actions.Transform;

/// <summary>A setting that takes any text as it is: the prompt, the ghost text, the info command and the labels.</summary>
/// <param name="name">The setting's name in the actions.</param>
/// <param name="set">Sets it.</param>
internal sealed class FzfTextSetting(string name, Action<IFzfSettingsService, string> set) : FzfSettingTarget(name)
{
    /// <inheritdoc/>
    public override void Set(FzfActionContext context, string value) => set(context.Get<IFzfSettingsService>(), value);
}

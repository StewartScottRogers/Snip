using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options;

namespace Snip.Fzf.Actions.Transform;

/// <summary>The pointer, which a text wider than two columns leaves as it was (measured: <c>change-pointer(abc)</c> does nothing).</summary>
internal sealed class FzfPointerSetting() : FzfSettingTarget("pointer")
{
    private const int MaximumWidth = 2;

    /// <inheritdoc/>
    public override void Set(FzfActionContext context, string value)
    {
        if (FzfDisplayWidth.Of(value) <= MaximumWidth)
        {
            context.Get<IFzfSettingsService>().Pointer = value;
        }
    }
}

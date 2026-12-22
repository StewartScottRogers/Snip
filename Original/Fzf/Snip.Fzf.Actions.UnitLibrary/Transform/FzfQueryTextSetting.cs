using Snip.Fzf.Actions.Editing;
using Snip.Fzf.Actions.Registry;

namespace Snip.Fzf.Actions.Transform;

/// <summary>The query, or the text searched in its place (<c>transform-search</c>); their <c>change-query</c> and <c>search</c> are the editing group's.</summary>
/// <param name="name">The setting's name in the actions.</param>
/// <param name="set">Sets it.</param>
internal sealed class FzfQueryTextSetting(string name, Action<IFzfQueryService, string> set) : FzfSettingTarget(name)
{
    /// <inheritdoc/>
    public override void Set(FzfActionContext context, string value) => set(context.Get<IFzfQueryService>(), value);
}

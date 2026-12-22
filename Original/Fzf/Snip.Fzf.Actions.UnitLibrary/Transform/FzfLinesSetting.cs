using Snip.Fzf.Actions.Registry;

namespace Snip.Fzf.Actions.Transform;

/// <summary>
/// The header or the footer: every line of the text, less one final line feed; an empty text removes the section
/// (measured: <c>transform-header(true)</c> leaves no header line).
/// </summary>
/// <param name="name">The setting's name in the actions.</param>
/// <param name="set">Sets its lines.</param>
internal sealed class FzfLinesSetting(string name, Action<IFzfSettingsService, IReadOnlyList<string>> set) : FzfSettingTarget(name)
{
    /// <inheritdoc/>
    public override bool TakesEveryLine => true;

    /// <inheritdoc/>
    public override void Set(FzfActionContext context, string value) => set(context.Get<IFzfSettingsService>(), LinesOf(value));

    private static string[] LinesOf(string value) =>
        value.Length == 0 ? [] : (value.EndsWith('\n') ? value[..^1] : value).Split('\n');
}

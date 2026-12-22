using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Actions.Transform;

[assembly: FzfActionGroup<FzfTransformActionGroup>]

namespace Snip.Fzf.Actions.Transform;

/// <summary>
/// fzf 0.76.0's actions that change a setting at run time (<c>doAction</c> in <c>src/terminal.go</c>, MIT): each
/// setting's <c>change-NAME</c>, <c>transform-NAME</c> and <c>bg-transform-NAME</c>, with <c>transform</c>,
/// <c>bg-transform</c>, <c>bg-cancel</c>, <c>change-multi</c> and <c>trigger</c>. The finder provides
/// <see cref="IFzfSettingsService"/>, <see cref="IFzfChildEnvironmentSource"/> and <see cref="FzfBackgroundTransforms"/>.
/// </summary>
public sealed class FzfTransformActionGroup : IFzfActionGroup
{
    /// <inheritdoc/>
    public void Register(FzfActionRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        foreach (FzfSettingTarget setting in (FzfSettingTarget[])[.. TextSettings(), .. BoxLabels(), .. SectionLabels(), .. CheckedSettings()])
        {
            registry.Add(new FzfChangeSettingAction(setting));
            AddTransforms(registry, $"transform-{setting.Name}", setting);
        }

        // change-query and search are the editing group's.
        AddTransforms(registry, "transform-query", new FzfQueryTextSetting("query", (query, text) => query.Editor.ChangeQuery(text)));
        AddTransforms(registry, "transform-search", new FzfQueryTextSetting("search", (query, text) => query.SearchInput.Override(text)));
        AddTransforms(registry, "transform", new FzfActionListTarget());
        registry.Add(new FzfCancelBackgroundTransformsAction());
        registry.Add(new FzfChangeMultiAction());
        registry.Add(new FzfTriggerAction());
    }

    private static void AddTransforms(FzfActionRegistry registry, string name, IFzfTransformTarget target)
    {
        registry.Add(new FzfTransformAction(name, target));
        registry.Add(new FzfBackgroundTransformAction($"bg-{name}", target));
    }

    private static FzfSettingTarget[] TextSettings() =>
    [
        new FzfTextSetting("prompt", (settings, text) => settings.Prompt = text),
        new FzfTextSetting("ghost", (settings, text) => settings.Ghost = text),
        new FzfTextSetting("info-command", (settings, text) => settings.InfoCommand = text),
    ];

    private static FzfSettingTarget[] BoxLabels() =>
    [
        new FzfTextSetting("border-label", (settings, text) => settings.BorderLabel = text),
        new FzfTextSetting("list-label", (settings, text) => settings.ListLabel = text),
        new FzfTextSetting("preview-label", (settings, text) => settings.PreviewLabel = text),
    ];

    private static FzfSettingTarget[] SectionLabels() =>
    [
        new FzfTextSetting("input-label", (settings, text) => settings.InputLabel = text),
        new FzfTextSetting("header-label", (settings, text) => settings.HeaderLabel = text),
        new FzfTextSetting("footer-label", (settings, text) => settings.FooterLabel = text),
    ];

    private static FzfSettingTarget[] CheckedSettings() =>
    [
        new FzfLinesSetting("header", (settings, lines) => settings.Header = lines),
        new FzfLinesSetting("footer", (settings, lines) => settings.Footer = lines),
        new FzfHeaderLinesSetting(),
        new FzfPointerSetting(),
        new FzfNthSetting(),
        new FzfWithNthSetting(),
    ];
}

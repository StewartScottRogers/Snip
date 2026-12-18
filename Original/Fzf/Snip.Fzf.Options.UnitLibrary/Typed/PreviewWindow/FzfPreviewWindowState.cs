using Snip.Fzf.Options.Typed.Border;

namespace Snip.Fzf.Options.Typed.PreviewWindow;

/// <summary>
/// The preview window layout while the options are applied, with the border style a border option without a style
/// takes at that point (fzf's <c>defaultBorderShape</c>, which <c>--style</c> changes).
/// </summary>
/// <param name="Spec">The layout so far.</param>
/// <param name="DefaultBorder">The default border style so far.</param>
internal readonly record struct FzfPreviewWindowState(FzfPreviewWindowSpec Spec, FzfBorderStyle DefaultBorder)
{
    /// <summary>Applies one option, as fzf 0.76.0's <c>parseOptions</c> does to <c>opts.Preview</c>; other options leave it.</summary>
    public FzfPreviewWindowState Apply(string name, string? value, FzfBorderStyle platformDefault) => name switch
    {
        "preview-window" => this with { Spec = FzfPreviewWindowChecks.ApplyPreviewWindow(Spec, value!, DefaultBorder) },
        "preview-border" => this with { Spec = Spec with { Border = value is null ? DefaultBorder : FzfBorderStyleNames.Parse(value) } },
        "no-preview-border" => this with { Spec = Spec with { Border = FzfBorderStyle.None } },
        "style" => WithPreset(value!, platformDefault),
        _ => this,
    };

    /// <summary>fzf's <c>applyPreset</c>, for the preview: <c>default</c>, <c>minimal</c> or <c>full[:STYLE]</c>.</summary>
    private FzfPreviewWindowState WithPreset(string preset, FzfBorderStyle platformDefault) => preset.ToLowerInvariant() switch
    {
        "default" => new(Spec with { Border = platformDefault, Info = true }, platformDefault),
        "minimal" => new(Spec with { Border = FzfBorderStyle.Line, Info = false }, platformDefault),
        _ => WithFullPreset(FzfBorderStyles.FullPresetStyle(preset, platformDefault)),
    };

    private FzfPreviewWindowState WithFullPreset(FzfBorderStyle style) => new(Spec with { Border = style, Info = true }, style);
}

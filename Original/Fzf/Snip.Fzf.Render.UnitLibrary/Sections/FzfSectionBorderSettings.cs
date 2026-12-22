using Snip.Fzf.Options;
using Snip.Fzf.Render.Borders;

namespace Snip.Fzf.Render.Sections;

/// <summary>The options <see cref="FzfSectionBorderPainter"/> draws the borders of the input, header and footer with.</summary>
public sealed record FzfSectionBorderSettings
{
    /// <summary>fzf's defaults: Unicode characters and no labels.</summary>
    public static FzfSectionBorderSettings Default { get; } = new();

    /// <summary>Whether borders are drawn with Unicode characters (<c>--no-unicode</c> turns it off).</summary>
    public bool Unicode { get; init; } = true;

    /// <summary>The input's label (<c>--input-label</c>, <c>--input-label-pos</c>).</summary>
    public FzfSectionLabel InputLabel { get; init; } = FzfSectionLabel.None;

    /// <summary>The header's label (<c>--header-label</c>, <c>--header-label-pos</c>).</summary>
    public FzfSectionLabel HeaderLabel { get; init; } = FzfSectionLabel.None;

    /// <summary>The footer's label (<c>--footer-label</c>, <c>--footer-label-pos</c>).</summary>
    public FzfSectionLabel FooterLabel { get; init; } = FzfSectionLabel.None;

    /// <summary>The settings the options leave.</summary>
    /// <param name="options">The parsed options.</param>
    /// <returns>The settings.</returns>
    public static FzfSectionBorderSettings From(FzfOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return new FzfSectionBorderSettings
        {
            Unicode = options.InteractiveOrder.LastOrDefault(option => option.Key is "unicode" or "no-unicode").Key != "no-unicode",
            InputLabel = LabelOf(options, "input-label"),
            HeaderLabel = LabelOf(options, "header-label"),
            FooterLabel = LabelOf(options, "footer-label"),
        };
    }

    private static FzfSectionLabel LabelOf(FzfOptions options, string name) => new(
        options.InteractiveSettings.GetValueOrDefault(name) ?? string.Empty,
        FzfLabelPosition.Parse(options.InteractiveSettings.GetValueOrDefault(name + "-pos")));
}

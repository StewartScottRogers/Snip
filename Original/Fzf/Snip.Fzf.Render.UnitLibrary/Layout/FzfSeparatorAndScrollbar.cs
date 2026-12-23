using Snip.Fzf.Options;

namespace Snip.Fzf.Render.Layout;

/// <summary>
/// The separator and scrollbar the options leave, as fzf 0.76.0's <c>src/options.go</c> applies them in turn:
/// <c>--separator</c>, <c>--scrollbar</c>, their <c>--no-</c> forms, and <c>--style</c>, whose <c>minimal</c> preset
/// removes both and whose other presets restore fzf's defaults. The layout, the info line and the preview read them
/// here, so none shows a sign another leaves no room for; <c>FzfAdvancedListSettings</c> reads the list's scrollbar by the same rules.
/// </summary>
/// <param name="Separator">The <c>--separator</c> text; empty for none, <see langword="null"/> for fzf's default.</param>
/// <param name="Scrollbar">The <c>--scrollbar</c> characters, the list's and then the preview's; empty for none, <see langword="null"/> for fzf's default.</param>
internal readonly record struct FzfSeparatorAndScrollbar(string? Separator, string? Scrollbar)
{
    /// <summary>What <see cref="FzfOptions.InteractiveOrder"/> leaves.</summary>
    /// <param name="options">The parsed options.</param>
    /// <returns>The separator and scrollbar.</returns>
    public static FzfSeparatorAndScrollbar From(FzfOptions options) =>
        options.InteractiveOrder.Aggregate(default(FzfSeparatorAndScrollbar), (signs, option) => signs.Apply(option.Key, option.Value));

    private FzfSeparatorAndScrollbar Apply(string name, string? value) => name switch
    {
        "separator" => this with { Separator = value },
        "no-separator" => this with { Separator = string.Empty },
        "scrollbar" => this with { Scrollbar = value },
        "no-scrollbar" => this with { Scrollbar = string.Empty },
        "style" => OfPreset(value!),
        _ => this,
    };

    /// <summary>fzf's <c>applyPreset</c>, for these two.</summary>
    private static FzfSeparatorAndScrollbar OfPreset(string preset) =>
        preset.Equals("minimal", StringComparison.OrdinalIgnoreCase) ? new(string.Empty, string.Empty) : default;
}

using System.Collections.Frozen;

namespace Snip.Fzf.Options.Typed.Sizes;

/// <summary>
/// fzf 0.76.0's height, margin, padding, layout and popup options after every option is read, as its
/// <c>parseOptions</c> leaves them: each of <c>--height</c>, <c>--min-height</c>, <c>--margin</c>, <c>--padding</c>,
/// <c>--layout</c> and <c>--tmux</c> replaces what came before, and so do their <c>--no-</c> forms, <c>--reverse</c>,
/// <c>--no-reverse</c> and <c>--popup</c>.
/// </summary>
/// <param name="Height">The finder's height (<c>--height</c>), or <see langword="null"/> for full screen (the default, and <c>--no-height</c>).</param>
/// <param name="MinimumHeight">The least height a percentage <paramref name="Height"/> gives (<c>--min-height</c>).</param>
/// <param name="Margin">The space around the finder (<c>--margin</c>; <c>--no-margin</c> clears it).</param>
/// <param name="Padding">The space inside the finder's border (<c>--padding</c>; <c>--no-padding</c> clears it).</param>
/// <param name="Layout">Where the input sits and which way the list grows.</param>
/// <param name="Popup">The tmux or Zellij popup asked for (<c>--tmux</c>, <c>--popup</c>), or <see langword="null"/> for none.</param>
public sealed record FzfSizes(FzfHeight? Height, FzfMinimumHeight MinimumHeight, FzfSides Margin, FzfSides Padding, FzfLayout Layout, FzfPopup? Popup)
{
    /// <summary>fzf's defaults: full screen, <c>--min-height=10+</c>, no margin or padding, the default layout and no popup.</summary>
    public static FzfSizes Default { get; } = new(null, FzfMinimumHeight.Default, FzfSides.None, FzfSides.None, FzfLayout.Default, null);

    private static readonly FrozenDictionary<string, Func<FzfSizes, string?, FzfSizes>> Effects =
        new Dictionary<string, Func<FzfSizes, string?, FzfSizes>>
        {
            ["height"] = (sizes, value) => sizes with { Height = FzfLayoutChecks.ParseHeight(value!) },
            ["no-height"] = (sizes, _) => sizes with { Height = null },
            ["min-height"] = (sizes, value) => sizes with { MinimumHeight = FzfLayoutChecks.ParseMinimumHeight(value!) },
            ["margin"] = (sizes, value) => sizes with { Margin = FzfLayoutChecks.ParseMargin(value!, "margin") },
            ["no-margin"] = (sizes, _) => sizes with { Margin = FzfSides.None },
            ["padding"] = (sizes, value) => sizes with { Padding = FzfLayoutChecks.ParseMargin(value!, "padding") },
            ["no-padding"] = (sizes, _) => sizes with { Padding = FzfSides.None },
            ["layout"] = (sizes, value) => sizes with { Layout = FzfLayoutChecks.ParseLayout(value!) },
            ["reverse"] = (sizes, _) => sizes with { Layout = FzfLayout.Reverse },
            ["no-reverse"] = (sizes, _) => sizes with { Layout = FzfLayout.Default },
            ["tmux"] = (sizes, value) => sizes with { Popup = FzfLayoutChecks.ParsePopup(value) },
            ["popup"] = (sizes, value) => sizes with { Popup = FzfLayoutChecks.ParsePopup(value) },
            ["no-tmux"] = (sizes, _) => sizes with { Popup = null },
            ["no-popup"] = (sizes, _) => sizes with { Popup = null },
        }.ToFrozenDictionary(StringComparer.Ordinal);

    /// <summary>The sizes and layout of parsed options, applying each option in the order read.</summary>
    public static FzfSizes From(FzfOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return options.InteractiveOrder.Aggregate(Default, Apply);
    }

    private static FzfSizes Apply(FzfSizes sizes, KeyValuePair<string, string?> option) =>
        Effects.TryGetValue(option.Key, out Func<FzfSizes, string?, FzfSizes>? effect) ? effect(sizes, option.Value) : sizes;
}

using System.Collections.Frozen;

namespace Snip.Fzf.Options.Typed.Info;

/// <summary>fzf 0.76.0's match counter style after its options (<c>Options.InfoStyle</c> and <c>InfoPrefix</c>).</summary>
/// <param name="Placement">Where the counter is shown.</param>
/// <param name="Prefix">The text before an inline counter; fzf keeps it as the options left it, even for a placement that does not show it.</param>
public sealed record FzfInfoStyle(FzfInfoPlacement Placement, string Prefix)
{
    /// <summary>The prefix <c>--info=inline</c> and <c>--inline-info</c> give an inline counter.</summary>
    public const string DefaultInlinePrefix = " < ";

    private static readonly FrozenDictionary<string, FzfInfoStyle> NamedStyles = new Dictionary<string, FzfInfoStyle>
    {
        ["default"] = new(FzfInfoPlacement.Default, string.Empty),
        ["right"] = new(FzfInfoPlacement.Right, string.Empty),
        ["inline"] = new(FzfInfoPlacement.Inline, DefaultInlinePrefix),
        ["inline-right"] = new(FzfInfoPlacement.InlineRight, string.Empty),
        ["hidden"] = new(FzfInfoPlacement.Hidden, string.Empty),
    }.ToFrozenDictionary(StringComparer.Ordinal);

    private static readonly (string Prefix, FzfInfoPlacement Placement)[] InlineForms =
    [
        ("inline:", FzfInfoPlacement.Inline), ("inline-right:", FzfInfoPlacement.InlineRight),
    ];

    /// <summary>The style before any option: <see cref="FzfInfoPlacement.Default"/> with no prefix.</summary>
    public static FzfInfoStyle Default { get; } = new(FzfInfoPlacement.Default, string.Empty);

    /// <summary>
    /// The counter style the options leave, as fzf 0.76.0 builds it: each option in
    /// <see cref="FzfOptions.InteractiveOrder"/> applies in turn. <c>--info</c> sets both; <c>--inline-info</c> sets
    /// <see cref="FzfInfoPlacement.Inline"/> with <see cref="DefaultInlinePrefix"/>; <c>--no-inline-info</c> and
    /// <c>--style default</c> or <c>minimal</c> set <see cref="FzfInfoPlacement.Default"/>, <c>--style full</c>
    /// <see cref="FzfInfoPlacement.InlineRight"/>, and <c>--no-info</c> <see cref="FzfInfoPlacement.Hidden"/>, each
    /// keeping the prefix.
    /// </summary>
    /// <param name="options">The parsed options.</param>
    /// <returns>The counter style.</returns>
    public static FzfInfoStyle From(FzfOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return options.InteractiveOrder.Aggregate(Default, (style, option) => style.Apply(option.Key, option.Value));
    }

    /// <summary>fzf's <c>parseInfoStyle</c>: <c>default</c>, <c>right</c>, <c>hidden</c> or <c>inline[-right][:PREFIX]</c>, a line feed in the prefix read as a space.</summary>
    internal static FzfInfoStyle Parse(string value)
    {
        if (NamedStyles.TryGetValue(value, out FzfInfoStyle? named))
        {
            return named;
        }

        foreach ((string prefix, FzfInfoPlacement placement) in InlineForms)
        {
            if (value.StartsWith(prefix, StringComparison.Ordinal))
            {
                return new FzfInfoStyle(placement, value[prefix.Length..].Replace('\n', ' '));
            }
        }

        throw new FzfOptionsException("invalid info style (expected: default|right|hidden|inline[-right][:PREFIX])");
    }

    private FzfInfoStyle Apply(string name, string? value) => name switch
    {
        "info" => Parse(value!),
        "inline-info" => new FzfInfoStyle(FzfInfoPlacement.Inline, DefaultInlinePrefix),
        "no-inline-info" => this with { Placement = FzfInfoPlacement.Default },
        "no-info" => this with { Placement = FzfInfoPlacement.Hidden },
        "style" => this with { Placement = StylePlacement(value!) },
        _ => this,
    };

    private static FzfInfoPlacement StylePlacement(string preset) =>
        preset.ToLowerInvariant() is "default" or "minimal" ? FzfInfoPlacement.Default : FzfInfoPlacement.InlineRight;
}

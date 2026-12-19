namespace Snip.Fzf.Options.Typed.Sizes;

/// <summary>The four sides of <c>--margin</c> or <c>--padding</c>, as fzf 0.76.0's <c>parseMargin</c> spreads one to four sizes.</summary>
/// <param name="Top">The top side.</param>
/// <param name="Right">The right side.</param>
/// <param name="Bottom">The bottom side.</param>
/// <param name="Left">The left side.</param>
public readonly record struct FzfSides(FzfSize Top, FzfSize Right, FzfSize Bottom, FzfSize Left)
{
    /// <summary>No margin or padding on any side, fzf's default and what <c>--no-margin</c> and <c>--no-padding</c> give.</summary>
    public static FzfSides None { get; } = default;
}

namespace Snip.Fzf.Options.Typed.Sizes;

/// <summary>
/// fzf 0.76.0's <c>--tmux</c> and <c>--popup</c> options, its <c>tmuxOptions</c>, kept as parsed: the finder does
/// not open a tmux or Zellij popup (ADR-0161).
/// </summary>
/// <param name="Position">Where the popup opens.</param>
/// <param name="Width">The popup's width.</param>
/// <param name="Height">The popup's height.</param>
/// <param name="BorderNative">Whether <c>border-native</c> was given: the multiplexer draws the border.</param>
public sealed record FzfPopup(FzfPopupPosition Position, FzfSize Width, FzfSize Height, bool BorderNative)
{
    /// <summary>The popup <c>--tmux</c> without a value opens: centred, half the width and half the height.</summary>
    public static FzfPopup Default { get; } = new(FzfPopupPosition.Center, FzfSize.Percent(50), FzfSize.Percent(50), false);
}

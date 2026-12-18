namespace Snip.Fzf.Options.Typed.Sizes;

/// <summary>fzf 0.76.0's <c>--height=[~][-]HEIGHT[%]</c>, its <c>heightSpec</c>.</summary>
/// <param name="Size">The height; a size of zero means full screen, as it does in fzf.</param>
/// <param name="Adaptive">Whether <c>~</c> was given: the finder shrinks to fit its content, up to <paramref name="Size"/>.</param>
/// <param name="FromTerminalHeight">Whether <c>-</c> was given: the height is the terminal's height less <paramref name="Size"/>.</param>
public readonly record struct FzfHeight(FzfSize Size, bool Adaptive, bool FromTerminalHeight);

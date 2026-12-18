namespace Snip.Fzf.Options.Typed.Theme;

/// <summary>A colour of fzf 0.76.0's theme, its <c>tui.Color</c>.</summary>
/// <param name="Kind">How the colour is given.</param>
/// <param name="Value">The ANSI index for <see cref="FzfColorKind.Ansi"/>, <c>0xRRGGBB</c> for <see cref="FzfColorKind.Rgb"/>, otherwise <c>0</c>.</param>
public readonly record struct FzfColor(FzfColorKind Kind, int Value)
{
    /// <summary>No colour set.</summary>
    public static FzfColor Undefined { get; } = new(FzfColorKind.Undefined, 0);

    /// <summary>The terminal's default colour.</summary>
    public static FzfColor Default { get; } = new(FzfColorKind.Default, 0);

    /// <summary>Whether a colour is set (anything but <see cref="FzfColorKind.Undefined"/>).</summary>
    public bool IsDefined => Kind != FzfColorKind.Undefined;

    /// <summary>The ANSI colour <paramref name="index"/>, <c>0</c> to <c>255</c>.</summary>
    /// <param name="index">The ANSI colour index.</param>
    /// <returns>The colour.</returns>
    public static FzfColor Ansi(int index) => new(FzfColorKind.Ansi, index);

    /// <summary>The 24-bit colour <c>0xRRGGBB</c>.</summary>
    /// <param name="rgb">The red, green and blue bytes, red highest.</param>
    /// <returns>The colour.</returns>
    public static FzfColor Rgb(int rgb) => new(FzfColorKind.Rgb, rgb);
}

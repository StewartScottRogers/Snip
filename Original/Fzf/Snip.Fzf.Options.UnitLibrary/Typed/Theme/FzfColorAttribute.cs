namespace Snip.Fzf.Options.Typed.Theme;

/// <summary>One theme element's colour and text attributes, fzf 0.76.0's <c>tui.ColorAttr</c>.</summary>
/// <param name="Color">The colour.</param>
/// <param name="Attributes">The text attributes.</param>
public readonly record struct FzfColorAttribute(FzfColor Color, FzfTextAttributes Attributes)
{
    /// <summary>Neither colour nor attributes set: the element inherits both.</summary>
    public static FzfColorAttribute Undefined { get; } = new(FzfColor.Undefined, FzfTextAttributes.None);

    /// <summary>The terminal's default colour with no attributes set.</summary>
    public static FzfColorAttribute DefaultColor { get; } = new(FzfColor.Default, FzfTextAttributes.None);

    /// <summary>The ANSI colour <paramref name="index"/> with no attributes set.</summary>
    /// <param name="index">The ANSI colour index.</param>
    /// <returns>The colour attribute.</returns>
    public static FzfColorAttribute Ansi(int index) => new(FzfColor.Ansi(index), FzfTextAttributes.None);
}

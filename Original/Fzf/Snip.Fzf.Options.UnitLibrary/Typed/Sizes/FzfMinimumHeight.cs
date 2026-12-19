namespace Snip.Fzf.Options.Typed.Sizes;

/// <summary>fzf 0.76.0's <c>--min-height=HEIGHT[+]</c>, the least height a percentage <c>--height</c> gives.</summary>
/// <param name="Lines">The least number of lines.</param>
/// <param name="AddsSectionLines">
/// Whether <c>+</c> was given (and so by default): fzf adds the lines its borders, input, header and preview take
/// to <paramref name="Lines"/>.
/// </param>
public readonly record struct FzfMinimumHeight(int Lines, bool AddsSectionLines)
{
    /// <summary>fzf's default, <c>10+</c>.</summary>
    public static FzfMinimumHeight Default { get; } = new(10, true);
}

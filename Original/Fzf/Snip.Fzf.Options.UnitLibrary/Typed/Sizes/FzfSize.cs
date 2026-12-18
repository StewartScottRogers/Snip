namespace Snip.Fzf.Options.Typed.Sizes;

/// <summary>
/// One size as fzf 0.76.0 reads it (its <c>sizeSpec</c>): a number of lines or columns (<c>N</c>), or a
/// percentage of the space there is (<c>N%</c>).
/// </summary>
/// <param name="Value">The number of lines or columns, or the percentage; never negative.</param>
/// <param name="IsPercent">Whether <paramref name="Value"/> is a percentage.</param>
public readonly record struct FzfSize(double Value, bool IsPercent)
{
    /// <summary>A fixed number of lines or columns.</summary>
    public static FzfSize Fixed(double value) => new(value, false);

    /// <summary>A percentage of the space there is.</summary>
    public static FzfSize Percent(double value) => new(value, true);
}

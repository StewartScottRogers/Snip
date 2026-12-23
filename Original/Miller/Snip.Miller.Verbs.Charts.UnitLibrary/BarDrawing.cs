using System.Text;

namespace Snip.Miller.Verbs.Charts;

/// <summary>
/// Draws <c>bar</c>'s bars. mlr draws all of a width's bars before it reads a record, which takes memory with the
/// square of <c>-w</c>; this draws each when it is asked for (ADR-0287).
/// </summary>
internal sealed class BarDrawing
{
    /// <summary>The most characters a bar may have (ADR-0287).</summary>
    public const int LongestBar = 1 << 20;

    private readonly long width;
    private readonly string fill;
    private readonly string outOfBounds;
    private readonly string blank;

    /// <summary>Initializes a new instance of the <see cref="BarDrawing"/> class.</summary>
    /// <param name="width">How many of the texts a bar has (<c>-w</c>).</param>
    /// <param name="fill">The text for a bar's filled part.</param>
    /// <param name="outOfBounds">The text that starts an empty bar and ends a full one.</param>
    /// <param name="blank">The text for a bar's blank part.</param>
    /// <exception cref="VerbStoppedException">mlr panics on the width, or a bar would be longer than <see cref="LongestBar"/>.</exception>
    public BarDrawing(long width, string fill, string outOfBounds, string blank)
    {
        if (width < -1)
        {
            throw GoPanic.SliceLength();
        }

        if (width == 0)
        {
            throw GoPanic.NegativeRepeat();
        }

        long widest = Math.Max(fill.Length, blank.Length);
        if (width > LongestBar || ((width - 1) * widest) + Math.Max(widest, outOfBounds.Length) > LongestBar)
        {
            throw new VerbStoppedException($"mlr bar: -w {width} makes bars longer than {LongestBar} characters, the most snip data draws.\n");
        }

        this.width = width;
        this.fill = fill;
        this.outOfBounds = outOfBounds;
        this.blank = blank;
    }

    /// <summary>Draws the bar for a number between two limits.</summary>
    /// <param name="number">The number.</param>
    /// <param name="low">The number an empty bar stands for.</param>
    /// <param name="high">The number a full bar stands for.</param>
    /// <returns>The bar.</returns>
    /// <exception cref="VerbStoppedException">The width is -1, for which mlr has no bar and panics.</exception>
    public string Draw(double number, double low, double high)
    {
        long index = Math.Min(Math.Max(GoArithmetic.ToInt(this.width * (number - low) / (high - low)), 0), this.width);
        if (index < 0)
        {
            throw GoPanic.IndexOutOfRange(index, 0);
        }

        int filled = (int)index;
        int all = (int)this.width;
        StringBuilder bar = new();
        if (filled == 0)
        {
            return bar.Append(this.outOfBounds).Insert(this.outOfBounds.Length, this.blank, all - 1).ToString();
        }

        return filled == all
            ? bar.Insert(0, this.fill, all - 1).Append(this.outOfBounds).ToString()
            : bar.Insert(0, this.blank, all - filled).Insert(0, this.fill, filled).ToString();
    }
}

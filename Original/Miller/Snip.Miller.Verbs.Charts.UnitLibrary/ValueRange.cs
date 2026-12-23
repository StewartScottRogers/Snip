namespace Snip.Miller.Verbs.Charts;

/// <summary>
/// The lowest and highest of the numbers seen, compared as mlr does: a NaN that comes first stays both, and any other
/// NaN changes nothing.
/// </summary>
internal sealed class ValueRange
{
    /// <summary>Gets a value indicating whether a number has been seen.</summary>
    public bool HasNumbers { get; private set; }

    /// <summary>Gets the lowest number, or 0 when none has been seen.</summary>
    public double Low { get; private set; }

    /// <summary>Gets the highest number, or 0 when none has been seen.</summary>
    public double High { get; private set; }

    /// <summary>Widens the range to a number.</summary>
    /// <param name="number">The number.</param>
    public void Include(double number)
    {
        if (!this.HasNumbers || number < this.Low)
        {
            this.Low = number;
        }

        if (!this.HasNumbers || number > this.High)
        {
            this.High = number;
        }

        this.HasNumbers = true;
    }
}

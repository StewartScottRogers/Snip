namespace Snip.Miller.Verbs.Stats.Stats2;

/// <summary>The running sums stats2's accumulators keep for pairs (x, y).</summary>
internal sealed class BivariateSums
{
    /// <summary>Gets the count of pairs.</summary>
    public long Count { get; private set; }

    /// <summary>Gets the sum of x.</summary>
    public double SumX { get; private set; }

    /// <summary>Gets the sum of y.</summary>
    public double SumY { get; private set; }

    /// <summary>Gets the sum of x squared.</summary>
    public double SumX2 { get; private set; }

    /// <summary>Gets the sum of x times y.</summary>
    public double SumXY { get; private set; }

    /// <summary>Gets the sum of y squared.</summary>
    public double SumY2 { get; private set; }

    /// <summary>Takes one pair.</summary>
    /// <param name="x">The first value.</param>
    /// <param name="y">The second value.</param>
    public void Add(double x, double y)
    {
        this.Count++;
        this.SumX += x;
        this.SumY += y;
        this.SumX2 += x * x;
        this.SumXY += x * y;
        this.SumY2 += y * y;
    }
}

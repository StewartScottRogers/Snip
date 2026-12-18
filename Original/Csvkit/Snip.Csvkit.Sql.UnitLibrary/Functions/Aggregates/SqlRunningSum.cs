namespace Snip.Csvkit.Sql.Functions.Aggregates;

/// <summary>
/// A compensated (Kahan-Babushka-Neumaier) floating point sum, as SQLite 3.50.4's <c>sum()</c>, <c>total()</c> and
/// <c>avg()</c> keep: <c>sum()</c> of 0.1, 0.2 and 0.3 is exactly the double 0.6, not 0.6000000000000001, and an INTEGER
/// is added without losing its low bits, so 9007199254740993 plus 1.0 is 9007199254740994.0 (observed, sqlite3 3.50.4).
/// Once the sum is infinite the compensation is dropped: 1e308 plus 1e308 is <c>Inf</c>, and <c>+Inf</c> plus
/// <c>-Inf</c> is NaN, which SQLite answers as NULL (<c>lang_aggfunc.html</c>, "sum(X)").
/// </summary>
internal sealed class SqlRunningSum
{
    private double sum;
    private double compensation;

    /// <summary>The sum of everything added so far.</summary>
    internal double Value => double.IsFinite(sum) ? sum + compensation : sum;

    /// <summary>Adds a REAL.</summary>
    /// <param name="addend">The number.</param>
    internal void Add(double addend)
    {
        double next = sum + addend;
        if (double.IsFinite(next))
        {
            compensation += Math.Abs(sum) >= Math.Abs(addend) ? (sum - next) + addend : (addend - next) + sum;
        }

        sum = next;
    }

    /// <summary>Adds an INTEGER as its nearest double and the exact remainder the double leaves.</summary>
    /// <param name="addend">The integer.</param>
    internal void Add(long addend)
    {
        double nearest = addend;
        Add(nearest);
        Add((double)((Int128)addend - (Int128)nearest));
    }
}

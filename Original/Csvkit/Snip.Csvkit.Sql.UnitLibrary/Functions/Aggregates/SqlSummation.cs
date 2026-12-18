using Snip.Csvkit.Sql.Functions.Numeric;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Aggregates;

/// <summary>
/// The running state <c>sum()</c>, <c>total()</c> and <c>avg()</c> share (<c>lang_aggfunc.html</c>): the count of
/// non-NULL inputs, an exact 64-bit integer sum with an overflow flag, and a compensated REAL sum of every input.
/// An input is read as a number as SQLite reads it (observed, sqlite3 3.50.4): an INTEGER or REAL as it is; a TEXT that
/// is a well-formed number as that number, so <c>sum('3','4')</c> is the INTEGER 7 and <c>sum('3.0')</c> the REAL 3.0;
/// any other TEXT or BLOB as the REAL of its numeric prefix, so <c>'abc'</c> adds <c>0.0</c> and <c>'5x'</c> adds
/// <c>5.0</c>, and either makes the sum a REAL.
/// </summary>
internal sealed class SqlSummation
{
    private readonly SqlRunningSum realSum = new();
    private long integerSum;
    private bool integerOverflowed;
    private bool hasNonInteger;

    /// <summary>The number of non-NULL inputs.</summary>
    internal long Count { get; private set; }

    /// <summary>The compensated REAL sum of every input, <c>total()</c>'s value.</summary>
    internal double RealSum => realSum.Value;

    /// <summary>Adds one input; NULL is skipped.</summary>
    /// <param name="input">The input.</param>
    internal void Add(SqlValue input)
    {
        if (input.IsNull)
        {
            return;
        }

        Count++;
        SqlValue number = SqlNumericArguments.TryReadNumber(input, out SqlValue? read)
            ? read!
            : SqlValue.FromReal(SqlNumericArguments.ToReal(input));
        if (number.StorageClass == SqlStorageClass.Integer)
        {
            AddInteger(number.Integer);
        }
        else
        {
            hasNonInteger = true;
            realSum.Add(number.Real);
        }
    }

    /// <summary>
    /// <c>sum()</c>'s value: NULL with no inputs; a REAL when any input was not an integer; otherwise the INTEGER sum.
    /// </summary>
    /// <returns>The sum.</returns>
    /// <exception cref="SqlException">
    /// Every input was an integer and the sum overflowed 64 bits at any point: <c>integer overflow</c>.
    /// </exception>
    internal SqlValue Sum()
    {
        if (Count == 0)
        {
            return SqlValue.Null;
        }

        if (hasNonInteger)
        {
            return SqlValue.FromReal(RealSum);
        }

        return integerOverflowed ? throw new SqlException("integer overflow") : SqlValue.FromInteger(integerSum);
    }

    private void AddInteger(long addend)
    {
        realSum.Add(addend);
        long next = unchecked(integerSum + addend);
        integerOverflowed |= ((integerSum ^ next) & (addend ^ next)) < 0;
        integerSum = next;
    }
}

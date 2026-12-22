using System.Numerics;
using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Agatesql.Loading;

/// <summary>The rows each <c>connection.execute(insert, [...])</c> of agate-sql 0.7.3's <c>to_sql</c> is given (<c>agatesql/table.py</c> lines 294-303).</summary>
internal static class AgateSqlRowBatches
{
    /// <summary>
    /// Ports lines 294-303: every row at once with no chunk size, else
    /// <c>range((number_of_rows - 1) // chunk_size + 1)</c> slices of <c>chunk_size</c> rows, the last one shorter. A
    /// negative size gives only empty batches, and none at all for two rows or more, as Python's floor division and
    /// slices do.
    /// </summary>
    /// <param name="rows">The table's rows.</param>
    /// <param name="chunkSize">The chunk size, or <see langword="null"/>.</param>
    /// <returns>The batches, in order.</returns>
    /// <exception cref="PythonException"><c>ZeroDivisionError</c> for a chunk size of zero.</exception>
    internal static IEnumerable<IReadOnlyList<IReadOnlyList<object?>>> Split(IReadOnlyList<IReadOnlyList<object?>> rows, BigInteger? chunkSize)
    {
        if (chunkSize is not BigInteger size)
        {
            return [rows];
        }

        if (size.IsZero)
        {
            // CPython 3.14.0 Objects/longobject.c line 3136 (long_divrem).
            throw new PythonException("ZeroDivisionError", "division by zero");
        }

        int batches = (int)FloorDivide(rows.Count - 1, size) + 1;
        return size.Sign < 0
            ? Enumerable.Repeat<IReadOnlyList<IReadOnlyList<object?>>>([], Math.Max(batches, 0))
            : rows.Chunk((int)BigInteger.Min(size, int.MaxValue));
    }

    /// <summary>Python's <c>//</c>, which rounds towards minus infinity.</summary>
    private static BigInteger FloorDivide(BigInteger dividend, BigInteger divisor)
    {
        BigInteger quotient = BigInteger.DivRem(dividend, divisor, out BigInteger remainder);
        return remainder.Sign * divisor.Sign < 0 ? quotient - 1 : quotient;
    }
}

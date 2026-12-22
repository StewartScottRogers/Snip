using System.Numerics;
using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Agatesql.Loading;

/// <summary>Pins how many rows each INSERT execution takes (agate-sql 0.7.3 <c>agatesql/table.py</c> lines 294-303).</summary>
[TestClass]
public sealed class AgateSqlRowBatchesTests
{
    /// <summary>Line 295: with no chunk size every row goes at once, even when there is none.</summary>
    [TestMethod]
    [DataRow(0)]
    [DataRow(5)]
    public void Split_NoChunkSize_IsOneBatch(int rows)
    {
        Assert.AreEqual($"{rows}", Sizes(rows, null));
    }

    /// <summary>Lines 297-303: full batches, then the rest.</summary>
    [TestMethod]
    [DataRow(5, 2, "2,2,1")]
    [DataRow(4, 2, "2,2")]
    [DataRow(3, 1, "1,1,1")]
    [DataRow(3, 10, "3")]
    [DataRow(0, 2, "")]
    public void Split_ChunkSize_IsThatManyRowsEach(int rows, int chunkSize, string expected)
    {
        Assert.AreEqual(expected, Sizes(rows, chunkSize));
    }

    /// <summary>A chunk size past 32 bits takes every row at once.</summary>
    [TestMethod]
    public void Split_HugeChunkSize_IsOneBatch()
    {
        Assert.AreEqual("3", Sizes(3, BigInteger.Pow(10, 30)));
    }

    /// <summary>The batches hold the rows in order, none twice.</summary>
    [TestMethod]
    public void Split_ChunkSize_KeepsTheRowsInOrder()
    {
        IReadOnlyList<object?>[] rows = Rows(5);

        IReadOnlyList<object?>[] joined = [.. AgateSqlRowBatches.Split(rows, 2).SelectMany(batch => batch)];

        CollectionAssert.AreEqual(rows, joined);
    }

    /// <summary>
    /// A negative size: <c>(5 - 1) // -2 + 1</c> is no batch; <c>(1 - 1) // -2 + 1</c> is one, whose slice
    /// <c>rows[0:-2]</c> is empty; and with no rows <c>-1 // -1 + 1</c> is two.
    /// </summary>
    [TestMethod]
    [DataRow(5, -2, "")]
    [DataRow(5, -3, "")]
    [DataRow(1, -2, "0")]
    [DataRow(0, -1, "0,0")]
    public void Split_NegativeChunkSize_FollowsPythonsFloorDivision(int rows, int chunkSize, string expected)
    {
        Assert.AreEqual(expected, Sizes(rows, chunkSize));
    }

    /// <summary>CPython 3.14.0 <c>Objects/longobject.c</c> line 3136.</summary>
    [TestMethod]
    public void Split_ZeroChunkSize_IsZeroDivisionError()
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => AgateSqlRowBatches.Split(Rows(1), 0));

        Assert.AreEqual("ZeroDivisionError", error.TypeName);
        Assert.AreEqual("division by zero", error.Message);
    }

    private static IReadOnlyList<object?>[] Rows(int count) =>
        [.. Enumerable.Range(0, count).Select(row => (IReadOnlyList<object?>)[$"{row}"])];

    private static string Sizes(int rows, BigInteger? chunkSize) =>
        string.Join(",", AgateSqlRowBatches.Split(Rows(rows), chunkSize).Select(batch => batch.Count));
}

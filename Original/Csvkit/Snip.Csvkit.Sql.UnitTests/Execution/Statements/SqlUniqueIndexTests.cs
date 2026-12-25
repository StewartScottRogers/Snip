using Snip.Csvkit.Sql.Execution.Statements;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Statements;

/// <summary>When a UNIQUE index computes its rows' keys, and which row it says has a key.</summary>
[TestClass]
public sealed class SqlUniqueIndexTests
{
    private const long Failing = -1;

    private readonly List<long> computed = [];

    [TestMethod]
    public void AddAndRemove_NoKeyCompared_ComputeNoKey()
    {
        SqlUniqueIndex index = NewIndex();
        index.Add(1, Row(Failing));
        index.Add(2, Row(5));

        index.Remove(1);

        Assert.IsNull(index.FindConflict(null, null));
        Assert.IsEmpty(computed);
    }

    [TestMethod]
    public void FindConflict_AskedTwice_ComputesEachRowsKeyOnce()
    {
        SqlUniqueIndex index = NewIndex();
        index.Add(1, Row(5));
        index.Add(2, Row(6));
        Assert.AreEqual(1, index.FindConflict(Row(5), null));
        index.Add(3, Row(7));

        Assert.AreEqual(3, index.FindConflict(Row(7), null));
        CollectionAssert.AreEqual(new long[] { 1, 2, 3 }, computed);
    }

    [TestMethod]
    public void FindConflict_RowsOfOneKey_IsTheLargestOtherRowId()
    {
        SqlUniqueIndex index = NewIndex();
        index.Add(-3, Row(5));
        index.Add(4, Row(5));
        index.Add(-9, Row(5));

        Assert.AreEqual(4, index.FindConflict(Row(5), null));
        Assert.AreEqual(-3, index.FindConflict(Row(5), 4));
        index.Remove(4);
        Assert.AreEqual(-3, index.FindConflict(Row(5), null));
        Assert.AreEqual(-9, index.FindConflict(Row(5), -3));
        index.Remove(-3);
        Assert.IsNull(index.FindConflict(Row(5), -9));
        index.Remove(-9);
        Assert.IsNull(index.FindConflict(Row(5), null));
    }

    [TestMethod]
    public void FindConflict_RowWithNoKey_IsNeverInTheWay()
    {
        SqlUniqueIndex index = NewIndex();
        index.Add(1, [SqlValue.Null]);

        Assert.IsNull(index.FindConflict(Row(5), null));
        index.Remove(1);
        index.Add(1, Row(5));
        Assert.AreEqual(1, index.FindConflict(Row(5), null));
    }

    /// <summary>A key that cannot be computed might be the one looked for, so the answer is an error each time until its row is gone.</summary>
    [TestMethod]
    public void FindConflict_KeyThatCannotBeComputed_FailsUntilItsRowIsRemoved()
    {
        SqlUniqueIndex index = NewIndex();
        index.Add(1, Row(5));
        index.Add(2, Row(Failing));
        index.Add(3, Row(6));

        Assert.ThrowsExactly<SqlException>(() => index.FindConflict(Row(8), null));
        Assert.ThrowsExactly<SqlException>(() => index.FindConflict(Row(5), null));
        index.Remove(2);

        Assert.AreEqual(1, index.FindConflict(Row(5), null));
        Assert.AreEqual(3, index.FindConflict(Row(6), null));
        Assert.IsNull(index.FindConflict(Row(8), null));
    }

    private static SqlValue[] Row(long value) => [SqlValue.FromInteger(value)];

    private SqlUniqueIndex NewIndex() => new("t.a", [SqlCollations.Binary], null, KeyOf, () => new HashSet<int> { 0 });

    private SqlValue[]? KeyOf(long rowId, SqlValue[] row)
    {
        computed.Add(rowId);
        if (row[0].IsNull)
        {
            return null;
        }

        return row[0].Integer == Failing ? throw new SqlException("integer overflow") : row;
    }
}

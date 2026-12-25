using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Functions.Registry;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Select;

/// <summary>What <see cref="SqlTableReads"/> runs again after a change, and what it does not.</summary>
[TestClass]
public sealed class SqlTableReadsTests
{
    private static readonly SqlQualifiedName TableT = new(null, "t");

    private object? table = new();
    private long version;
    private int runs;

    [TestMethod]
    public void Of_NothingChanged_KeepsTheRows()
    {
        SqlTableReads reads = NewReads();
        SqlKeptContents first = reads.Of(null, () => ReadT(reads));

        SqlKeptContents second = reads.Of(first, () => ReadT(reads));

        Assert.AreSame(first, second);
        Assert.AreEqual(1, runs);
    }

    [TestMethod]
    public void Of_OnlyAnotherTableChanged_KeepsTheRows()
    {
        SqlTableReads reads = NewReads();
        SqlKeptContents first = reads.Of(null, () => ReadT(reads));
        version++;

        Assert.AreSame(first, reads.Of(first, () => ReadT(reads)));
        Assert.AreEqual(1L, first.Version);
    }

    [TestMethod]
    public void Of_WhatWasReadChangedOrIsGone_RunsAgain()
    {
        SqlTableReads reads = NewReads();
        SqlKeptContents first = reads.Of(null, () => ReadT(reads));
        version++;
        table = null;

        Assert.AreNotSame(first, reads.Of(first, () => ReadT(reads)));
        Assert.AreEqual(2, runs);
    }

    /// <summary>Also when the inner rows were kept, so that nothing was read as the outer ones were computed.</summary>
    [TestMethod]
    public void Of_OneOverAnother_ChangesWithWhatTheOtherRead()
    {
        SqlTableReads reads = NewReads();
        SqlKeptContents inner = reads.Of(null, () => ReadT(reads));
        SqlKeptContents outer = reads.Of(null, () => reads.Of(inner, () => ReadT(reads)).Contents);
        version++;
        table = new object();

        Assert.AreNotSame(outer, reads.Of(outer, () => ReadT(reads)));
    }

    [TestMethod]
    public void Of_RunFails_IsNoLongerRunning()
    {
        SqlTableReads reads = NewReads();
        Assert.ThrowsExactly<SqlException>(() => reads.Of(null, () => throw new SqlException("no")));

        reads.Note(TableT);

        Assert.IsEmpty(reads.Of(null, () => new SqlTableContents([], [])).Reads);
    }

    /// <summary>An environment whose tables nothing changes keeps everything.</summary>
    [TestMethod]
    public void Of_EnvironmentWithoutADatabase_KeepsTheRows()
    {
        SqlTableReads reads = new SqlSelectEnvironment(new FakeTableSource(), SqlFunctionRegistry.BuiltIn, DateTimeOffset.UnixEpoch).Reads;
        SqlKeptContents first = reads.Of(null, () => ReadT(reads));

        Assert.AreSame(first, reads.Of(first, () => ReadT(reads)));
    }

    private SqlTableReads NewReads() => new(_ => table, () => version);

    private SqlTableContents ReadT(SqlTableReads reads)
    {
        runs++;
        reads.Note(TableT);
        return new SqlTableContents([], []);
    }
}

using Snip.Csvkit.Sql;
using Snip.Csvkit.Sqlite.Reading;

namespace Snip.Csvkit.Sqlite.UnitTests.Reading;

/// <summary>The bound on how deep a schema's expressions nest, whatever nests them.</summary>
[TestClass]
public sealed class SqlNestingTests
{
    [TestMethod]
    [DataRow("(", "a", ")", 150)]
    [DataRow("NOT ", "a", "", 350)]
    [DataRow("", "a", "+a", 150)]
    [DataRow("abs(", "a", ")", 100)]
    [DataRow("(", "a", "+a+a+a)", 45, DisplayName = "Chains after a closing parenthesis count on")]
    public void RequireShallow_AtMostTheLimit_PassesAndPastItIsRefused(string before, string middle, string after, int allowed)
    {
        SqlNesting.RequireShallow(Check(before, middle, after, allowed));

        SqlException error = Assert.ThrowsExactly<SqlException>(() => SqlNesting.RequireShallow(Check(before, middle, after, 3 * allowed)));

        Assert.AreEqual("an expression nests too deeply (more than 400 tokens)", error.Message);
    }

    // Items of a list are beside one another, not inside.
    [TestMethod]
    public void RequireShallow_LongLists_Pass()
    {
        string columns = string.Join(", ", Enumerable.Range(1, 2000).Select(number => $"c{number} INTEGER NOT NULL CHECK(c{number} IN (1, 2, 3))"));

        SqlNesting.RequireShallow($"CREATE TABLE t({columns})");
    }

    [TestMethod]
    public void RequireShallow_UnmatchedParenthesis_IsLeftToTheParser()
    {
        SqlNesting.RequireShallow("CREATE TABLE t(a)), b)");
    }

    // The text this guards against ends the process when it reaches the parser.
    [TestMethod]
    public void Read_SchemaNestingVeryDeep_IsRefused()
    {
        byte[] file = new SqliteFileBuilder().Table("t", Check("(", "a", ")", 100_000)).Build();

        Assert.AreEqual("cannot load table t: an expression nests too deeply (more than 400 tokens)", DatabaseFiles.ErrorOf(file));
    }

    private static string Check(string before, string middle, string after, int count) =>
        $"CREATE TABLE t(a, CHECK({string.Concat(Enumerable.Repeat(before, count))}{middle}{string.Concat(Enumerable.Repeat(after, count))}))";
}

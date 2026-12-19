using Snip.Csvkit.Sql.Execution.Compound;
using Snip.Csvkit.Sql.Execution.Grouping;
using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Parsing.Select;
using Snip.Csvkit.Sql.Storage;
using Snip.Csvkit.Sql.UnitTests.Execution.Select;
using static Snip.Csvkit.Sql.UnitTests.Execution.Select.SelectQueries;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Compound;

/// <summary>
/// Runs a SELECT with every stage plugged in over the tables the sqlite3 3.50.4 shell was given when the expected rows
/// were observed, and writes the result as <see cref="SelectQueries.Show"/> does (the shell's <c>.headers on</c> and
/// <c>.mode quote</c>, with a header over no rows too):
/// <code>
/// CREATE TABLE t(a, b);
/// INSERT INTO t VALUES (3,'c'),(1,'a'),(2,'B'),(1,'a'),(NULL,'n'),(1.0,'z');
/// CREATE TABLE u(x COLLATE NOCASE, y);
/// INSERT INTO u VALUES (2,'b'),(5,'e'),(1,'A'),(4,'d');
/// CREATE TABLE e(a, b);
/// </code>
/// </summary>
internal static class CompoundQueries
{
    internal static SqlSelectEnvironment Environment() => SelectQueries.Environment(Tables()) with
    {
        Grouping = new SqlGroupingStage(),
        Compounds = new SqlCompoundRunner(),
        CommonTables = new SqlCommonTableBinder(),
    };

    internal static string Show(string sql) => Describe(new SqlSelectExecutor(Environment()).Execute(SqlSelectParser.Parse(sql)));

    internal static string ErrorOf(string sql) =>
        Assert.ThrowsExactly<SqlException>(() => new SqlSelectExecutor(Environment()).Execute(SqlSelectParser.Parse(sql))).Message;

    private static FakeTableSource Tables() => new FakeTableSource()
        .WithTable("t", [Column("a", SqlAffinity.Blob), Column("b", SqlAffinity.Blob)], [I(3), S("c")], [I(1), S("a")], [I(2), S("B")], [I(1), S("a")], [N, S("n")], [R(1.0), S("z")])
        .WithTable("u", [Column("x", SqlAffinity.Blob, SqlCollations.NoCase), Column("y", SqlAffinity.Blob)], [I(2), S("b")], [I(5), S("e")], [I(1), S("A")], [I(4), S("d")])
        .WithTable("e", [Column("a", SqlAffinity.Blob), Column("b", SqlAffinity.Blob)]);
}

using Snip.Csvkit.Sql.Execution.Compound;
using Snip.Csvkit.Sql.Execution.Grouping;
using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Parsing.Select;
using Snip.Csvkit.Sql.Storage;
using Snip.Csvkit.Sql.UnitTests.Execution.Select;
using static Snip.Csvkit.Sql.UnitTests.Execution.Select.SelectQueries;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Grouping;

/// <summary>
/// Runs a SELECT with every stage plugged in over the tables the sqlite3 3.50.4 shell was given when the expected rows
/// were observed, and writes the result as <see cref="SelectQueries.Show"/> does (the shell's <c>.headers on</c> and
/// <c>.mode quote</c>, but REALs to 15 significant digits and a header over no rows):
/// <code>
/// CREATE TABLE t(a, b, c);
/// INSERT INTO t VALUES (2,'x',5),(1,'y',3),(2,'z',9),(1,'w',3),(NULL,'n',1),(1.0,'v',7);
/// CREATE TABLE e(a, b);
/// CREATE TABLE n(x, y); INSERT INTO n VALUES (NULL,'p'),(NULL,'q'),(5,'r'),(NULL,'s');
/// CREATE TABLE m(x, y); INSERT INTO m VALUES (5,'p'),(NULL,'q'),(3,'r');
/// CREATE TABLE g(k, v); INSERT INTO g VALUES ('1','a'),(1,'b'),(1.0,'c'),('A','d'),('a','e'),(x'31','f');
/// </code>
/// </summary>
internal static class GroupingQueries
{
    internal static SqlSelectEnvironment Environment() => SelectQueries.Environment(Tables()) with
    {
        Grouping = new SqlGroupingStage(),
        Compounds = new SqlCompoundRunner(),
        CommonTables = new SqlCommonTableBinder(),
    };

    internal static string Show(string sql, SqlSelectEnvironment? environment = null) =>
        Describe(new SqlSelectExecutor(environment ?? Environment()).Execute(SqlSelectParser.Parse(sql)));

    internal static string ErrorOf(string sql) =>
        Assert.ThrowsExactly<SqlException>(() => new SqlSelectExecutor(Environment()).Execute(SqlSelectParser.Parse(sql))).Message;

    private static FakeTableSource Tables() => new FakeTableSource()
        .WithTable("t", [Untyped("a"), Untyped("b"), Untyped("c")], [I(2), S("x"), I(5)], [I(1), S("y"), I(3)], [I(2), S("z"), I(9)], [I(1), S("w"), I(3)], [N, S("n"), I(1)], [R(1.0), S("v"), I(7)])
        .WithTable("e", [Untyped("a"), Untyped("b")])
        .WithTable("n", [Untyped("x"), Untyped("y")], [N, S("p")], [N, S("q")], [I(5), S("r")], [N, S("s")])
        .WithTable("m", [Untyped("x"), Untyped("y")], [I(5), S("p")], [N, S("q")], [I(3), S("r")])
        .WithTable("g", [Untyped("k"), Untyped("v")], [S("1"), S("a")], [I(1), S("b")], [R(1.0), S("c")], [S("A"), S("d")], [S("a"), S("e")], [SqlValue.FromBlob("1"u8), S("f")]);

    private static SqlTableColumn Untyped(string name) => Column(name, SqlAffinity.Blob);
}

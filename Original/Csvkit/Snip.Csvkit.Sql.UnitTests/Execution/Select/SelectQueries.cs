using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Parsing.Select;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Select;

/// <summary>
/// Runs a SELECT over the tables the sqlite3 3.50.4 shell was given when the expected rows were observed, and writes the
/// result as that shell's <c>.headers on</c> and <c>.mode quote</c> show it, one line per row:
/// <code>
/// CREATE TABLE t(a INTEGER, b TEXT); INSERT INTO t VALUES(1,'x'),(2,'y'),(NULL,'z');
/// CREATE TABLE u(b TEXT, c REAL); INSERT INTO u VALUES('x',1.5),('y',2.5),('w',3.5);
/// CREATE TABLE v(a, b); INSERT INTO v VALUES(3,'p'),(1,'r'),(2,'q');
/// CREATE TABLE n(s TEXT COLLATE NOCASE, i INTEGER); INSERT INTO n VALUES('b',1),('A',2),('a',3),('B',NULL),(NULL,4);
/// CREATE TABLE w(Mixed, "q d"); INSERT INTO w VALUES(1,2);
/// CREATE TABLE e(a INTEGER);
/// </code>
/// The shell prints no header over no rows; here the header is always written.
/// </summary>
internal static class SelectQueries
{
    internal static FakeTableSource Tables() => new FakeTableSource()
        .WithTable("t", [Column("a", SqlAffinity.Integer), Column("b", SqlAffinity.Text)], [I(1), S("x")], [I(2), S("y")], [N, S("z")])
        .WithTable("u", [Column("b", SqlAffinity.Text), Column("c", SqlAffinity.Real)], [S("x"), R(1.5)], [S("y"), R(2.5)], [S("w"), R(3.5)])
        .WithTable("v", [Column("a", SqlAffinity.Blob), Column("b", SqlAffinity.Blob)], [I(3), S("p")], [I(1), S("r")], [I(2), S("q")])
        .WithTable("n", [Column("s", SqlAffinity.Text, SqlCollations.NoCase), Column("i", SqlAffinity.Integer)], [S("b"), I(1)], [S("A"), I(2)], [S("a"), I(3)], [S("B"), N], [N, I(4)])
        .WithTable("w", [Column("Mixed", SqlAffinity.Blob), Column("q d", SqlAffinity.Blob)], [I(1), I(2)])
        .WithTable("e", [Column("a", SqlAffinity.Integer)]);

    internal static SqlSelectEnvironment Environment(FakeTableSource? tables = null) =>
        new(tables ?? Tables(), SqlFunctionRegistry.BuiltIn, new DateTimeOffset(2026, 12, 18, 7, 9, 5, TimeSpan.Zero));

    internal static SqlSelectResult Run(string sql, SqlSelectEnvironment? environment = null) =>
        new SqlSelectExecutor(environment ?? Environment()).Execute(SqlSelectParser.Parse(sql));

    /// <summary>The result as the shell shows it: the quoted header, then each row, separated by line feeds.</summary>
    internal static string Show(string sql, SqlSelectEnvironment? environment = null) => Describe(Run(sql, environment));

    internal static string ErrorOf(string sql, SqlSelectEnvironment? environment = null) =>
        Assert.ThrowsExactly<SqlException>(() => Run(sql, environment)).Message;

    internal static string Describe(SqlSelectResult result) => string.Join(
        "\n",
        [string.Join(',', result.Columns.Select(column => Quote(column.Name))), .. result.Rows.Select(row => string.Join(',', row.Select(Quoted)))]);

    internal static SqlTableColumn Column(string name, SqlAffinity affinity, SqlCollation? collation = null) =>
        new(name, affinity, collation ?? SqlCollations.Binary);

    internal static SqlValue I(long value) => SqlValue.FromInteger(value);

    internal static SqlValue R(double value) => SqlValue.FromReal(value);

    internal static SqlValue S(string value) => SqlValue.FromText(value);

    internal static SqlValue N => SqlValue.Null;

    private static string Quoted(SqlValue value) => value.StorageClass switch
    {
        SqlStorageClass.Null => "NULL",
        SqlStorageClass.Text => Quote(value.Text),
        SqlStorageClass.Blob => "X'" + Convert.ToHexString(value.Blob.Span) + "'",
        _ => SqlAffinityConversion.ToText(value).Text,
    };

    private static string Quote(string text) => "'" + text.Replace("'", "''", StringComparison.Ordinal) + "'";
}

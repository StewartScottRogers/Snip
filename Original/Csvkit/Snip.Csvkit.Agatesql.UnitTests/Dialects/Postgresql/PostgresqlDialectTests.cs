using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.Agatesql.Schema;
using Snip.Csvkit.Agatesql.Tables;

namespace Snip.Csvkit.Agatesql.Dialects.Postgresql;

/// <summary>
/// Pins SQLAlchemy 2.1.10's <c>postgresql</c> dialect (<c>dialects/postgresql/base.py</c>) for agate-sql's tables. Every
/// expected statement and quoted name was measured from csvkit 2.2.0's <c>csvsql -i postgresql</c> (ADR-0195's container) on 2026-12-22, unless
/// a test says otherwise.
/// </summary>
[TestClass]
public sealed class PostgresqlDialectTests
{
    /// <summary>Registered as <c>postgresql</c>, with the 102 words of <c>RESERVED_WORDS</c> (lines 2005-2108).</summary>
    [TestMethod]
    public void Postgresql_Registered_UsesPostgresqlsReservedWords()
    {
        SqlDialect dialect = SqlDialectRegistry.Load("postgresql");

        Assert.AreSame(SqlDialectRegistry.Postgresql, dialect);
        Assert.HasCount(102, PostgresqlReservedWords.Words);
        Assert.AreSame(PostgresqlReservedWords.Words, dialect.Preparer.ReservedWords);
    }

    /// <summary>
    /// Every agate type with no None in its column: Number <c>DECIMAL</c> (agatesql/table.py line 190), Text
    /// <c>VARCHAR</c> with no length (line 199), Boolean <c>BOOLEAN</c>, Date <c>DATE</c>, DateTime
    /// <c>TIMESTAMP WITHOUT TIME ZONE</c> (base.py lines 3238-3246) and never NOT NULL, TimeDelta <c>INTERVAL</c>
    /// (table.py line 191, base.py lines 3258-3264).
    /// </summary>
    [TestMethod]
    public void Create_EveryTypeWithoutNulls_WritesPostgresqlText()
    {
        AgateTable table = EveryType(
            ["abc", AgateTables.Number("1.25"), true, new PythonDate(new DateOnly(2020, 1, 2)), new PythonDateTime(new DateTime(2020, 1, 2, 3, 4, 5), null), new PythonTimeDelta(0, 3723, 0)]);

        string statement = AgateSqlCreateStatement.Create(table, new AgateSqlTableOptions("n") { Dialect = "postgresql" });

        Assert.AreEqual(
            "CREATE TABLE n (\n\ttext VARCHAR NOT NULL, \n\tnum DECIMAL NOT NULL, \n\tflag BOOLEAN NOT NULL, \n\tday DATE NOT NULL, \n\tat TIMESTAMP WITHOUT TIME ZONE, \n\ttook INTERVAL NOT NULL\n);",
            statement);
    }

    /// <summary>Every agate type nullable, by a None in each column or by <c>--no-constraints</c>: the same types with no <c>NOT NULL</c>.</summary>
    [TestMethod]
    [DataRow(true, DisplayName = "a None in every column")]
    [DataRow(false, DisplayName = "--no-constraints")]
    public void Create_EveryTypeNullable_WritesNoNotNull(bool constraints)
    {
        AgateTable table = EveryType([null, null, null, null, null, null]);

        string statement = AgateSqlCreateStatement.Create(table, new AgateSqlTableOptions("n") { Dialect = "postgresql", Constraints = constraints });

        Assert.AreEqual(
            "CREATE TABLE n (\n\ttext VARCHAR, \n\tnum DECIMAL, \n\tflag BOOLEAN, \n\tday DATE, \n\tat TIMESTAMP WITHOUT TIME ZONE, \n\ttook INTERVAL\n);",
            statement);
    }

    /// <summary>
    /// <c>--db-schema My%s --tables select --unique-constraint order,text</c>: each name quoted by itself, and nothing after
    /// the closing parenthesis (<c>post_create_table</c>, lines 3016-3056).
    /// </summary>
    [TestMethod]
    public void Create_SchemaTableAndUniqueConstraint_QuotesEachName()
    {
        AgateTable table = AgateTables.Create(["text", "order"], [new AgateText(), new AgateNumber()], ["abc", AgateTables.Number("1.25")]);

        string statement = AgateSqlCreateStatement.Create(
            table,
            new AgateSqlTableOptions("select") { Dialect = "postgresql", DbSchema = "My%s", UniqueConstraint = ["order", "text"] });

        Assert.AreEqual(
            "CREATE TABLE \"My%%s\".\"select\" (\n\ttext VARCHAR NOT NULL, \n\t\"order\" DECIMAL NOT NULL, \n\tUNIQUE (\"order\", text)\n);",
            statement);
    }

    /// <summary>
    /// Reserved words, mixed case, a leading digit and punctuation are quoted with <c>"</c>, a <c>"</c> doubled, and <c>%</c>
    /// doubled as for the <c>pyformat</c> parameter style (<c>sql/compiler.py</c> lines 8268-8278); words only another dialect
    /// reserves are not quoted.
    /// </summary>
    [TestMethod]
    [DataRow("order", "\"order\"")]
    [DataRow("window", "\"window\"")]
    [DataRow("returning", "\"returning\"")]
    [DataRow("user", "\"user\"")]
    [DataRow("binary", "\"binary\"")]
    [DataRow("do", "\"do\"")]
    [DataRow("off", "\"off\"")]
    [DataRow("Big Name", "\"Big Name\"")]
    [DataRow("1st", "\"1st\"")]
    [DataRow("perc%t", "\"perc%%t\"")]
    [DataRow("q\"uote", "\"q\"\"uote\"")]
    [DataRow("back`tick", "\"back`tick\"")]
    [DataRow("rank", "rank")]
    [DataRow("key", "key")]
    [DataRow("index", "index")]
    [DataRow("values", "values")]
    [DataRow("long", "long")]
    public void Quote_Names_FollowPostgresqlsRules(string name, string expected)
    {
        Assert.AreEqual(expected, SqlDialectRegistry.Postgresql.Preparer.Quote(name));
    }

    /// <summary>
    /// The dialect's statement before agate-sql strips it, measured from SQLAlchemy 2.1.10's
    /// <c>str(CreateTable(...).compile(dialect=...))</c>.
    /// </summary>
    [TestMethod]
    public void CompileCreateTable_TimestampNotNull_WritesTimeZoneBeforeNotNull()
    {
        SqlTable table = new("t", null, [new SqlColumn("c", new SqlTimestampType(), Nullable: false)], []);

        string text = SqlDialectRegistry.Postgresql.CompileCreateTable(table);

        Assert.AreEqual("\nCREATE TABLE t (\n\tc TIMESTAMP WITHOUT TIME ZONE NOT NULL\n)\n\n", text);
    }

    /// <summary>A one-row table with a column of each type agate-sql maps.</summary>
    private static AgateTable EveryType(object?[] row) => AgateTables.Create(
        ["text", "num", "flag", "day", "at", "took"],
        [new AgateText(), new AgateNumber(), new AgateBoolean(), new AgateDate(), new AgateDateTime(), new AgateTimeDelta()],
        row);
}

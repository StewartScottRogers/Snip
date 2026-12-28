using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.Agatesql.Compiling;
using Snip.Csvkit.Agatesql.Tables;

namespace Snip.Csvkit.Agatesql.Dialects.Oracle;

/// <summary>
/// Pins SQLAlchemy 2.1.10's <c>oracle</c> dialect (<c>dialects/oracle/base.py</c>) for agate-sql's tables. Every
/// expected statement, quoted name and error was measured from csvkit 2.2.0's <c>csvsql -i oracle</c> (ADR-0195's
/// container) on 2026-12-27.
/// </summary>
[TestClass]
public sealed class OracleDialectTests
{
    /// <summary>Registered as <c>oracle</c>, with the 85 words of <c>RESERVED_WORDS</c> (base.py lines 1071-1081).</summary>
    [TestMethod]
    public void Oracle_Registered_UsesOraclesReservedWords()
    {
        SqlDialect dialect = SqlDialectRegistry.Load("oracle");

        Assert.AreSame(SqlDialectRegistry.Oracle, dialect);
        Assert.HasCount(85, OracleReservedWords.Words);
        Assert.AreSame(OracleReservedWords.Words, dialect.Preparer.ReservedWords);
    }

    /// <summary>
    /// Every agate type with no None in its column: Text <c>VARCHAR</c> with no length (base.py lines 1244-1246), Number
    /// <c>DECIMAL(38, scale)</c> (agatesql/table.py lines 215-225), Boolean <c>BOOLEAN</c>, DateTime <c>TIMESTAMP</c>
    /// and always nullable, TimeDelta <c>INTERVAL DAY TO SECOND</c> (lines 42-45, base.py lines 1148-1156).
    /// </summary>
    [TestMethod]
    public void Create_EveryTypeWithoutNulls_WritesOracleText()
    {
        string statement = AgateSqlCreateStatement.Create(EveryType(Values()), new AgateSqlTableOptions("n") { Dialect = "oracle" });

        Assert.AreEqual(
            "CREATE TABLE n (\n\ttext VARCHAR NOT NULL, \n\tnum DECIMAL(38, 2) NOT NULL, \n\tflag BOOLEAN NOT NULL, \n\tday DATE NOT NULL, \n\tat TIMESTAMP, \n\ttook INTERVAL DAY TO SECOND NOT NULL\n);",
            statement);
    }

    /// <summary>A None in every column, and <c>--no-constraints</c>, which also leaves the number no precision.</summary>
    [TestMethod]
    [DataRow(true, "DECIMAL(38, 2)")]
    [DataRow(false, "DECIMAL")]
    public void Create_EveryTypeWithNulls_WritesNoNotNull(bool constraints, string number)
    {
        AgateTable table = EveryType(Values(), [null, null, null, null, null, null]);

        string statement = AgateSqlCreateStatement.Create(table, new AgateSqlTableOptions("n") { Dialect = "oracle", Constraints = constraints });

        Assert.AreEqual(
            $"CREATE TABLE n (\n\ttext VARCHAR, \n\tnum {number}, \n\tflag BOOLEAN, \n\tday DATE, \n\tat TIMESTAMP, \n\ttook INTERVAL DAY TO SECOND\n);",
            statement);
    }

    /// <summary>
    /// Reserved words, mixed case, a leading digit, <c>$</c> or <c>_</c> (base.py lines 2051-2053) and punctuation are
    /// quoted with <c>"</c>, doubled inside a name, and <c>%</c> not; words only another dialect reserves are not.
    /// </summary>
    [TestMethod]
    [DataRow("order", "\"order\"")]
    [DataRow("level", "\"level\"")]
    [DataRow("uid", "\"uid\"")]
    [DataRow("comment", "\"comment\"")]
    [DataRow("minus", "\"minus\"")]
    [DataRow("_lead", "\"_lead\"")]
    [DataRow("_", "\"_\"")]
    [DataRow("1st", "\"1st\"")]
    [DataRow("$d", "\"$d\"")]
    [DataRow("Big Name", "\"Big Name\"")]
    [DataRow("UPPER", "\"UPPER\"")]
    [DataRow("caf\u00E9", "\"caf\u00E9\"")]
    [DataRow("q\"uote", "\"q\"\"uote\"")]
    [DataRow("br]k", "\"br]k\"")]
    [DataRow("back`tick", "\"back`tick\"")]
    [DataRow("back\\slash", "\"back\\slash\"")]
    [DataRow("new\nline", "\"new\nline\"")]
    [DataRow("perc%t", "\"perc%t\"")]
    [DataRow("semi;drop", "\"semi;drop\"")]
    [DataRow("a$b", "a$b")]
    [DataRow("plain_1", "plain_1")]
    [DataRow("rank", "rank")]
    [DataRow("file", "file")]
    [DataRow("identity", "identity")]
    public void Quote_Names_FollowOraclesRules(string name, string expected)
    {
        Assert.AreEqual(expected, SqlDialectRegistry.Oracle.Preparer.Quote(name));
    }

    /// <summary>A schema is quoted whole, as any name: <c>--db-schema</c> is not split at its dots.</summary>
    [TestMethod]
    public void Create_SchemaTableAndUniqueConstraint_QuotesEachName()
    {
        AgateTable table = AgateTables.Create(["text", "order"], [new AgateText(), new AgateNumber()], ["abcde", AgateTables.Number("1.25")]);

        string statement = AgateSqlCreateStatement.Create(
            table,
            new AgateSqlTableOptions("select") { Dialect = "oracle", DbSchema = "a.b]; DROP TABLE t--", UniqueConstraint = ["order", "text"] });

        Assert.AreEqual(
            "CREATE TABLE \"a.b]; DROP TABLE t--\".\"select\" (\n\ttext VARCHAR NOT NULL, \n\t\"order\" DECIMAL(38, 2) NOT NULL, \n\tUNIQUE (\"order\", text)\n);",
            statement);
    }

    /// <summary>A name holding one of SQLAlchemy's placeholder tokens is refused (<c>sql/compiler.py</c> lines 279-295).</summary>
    [TestMethod]
    public void Create_PlaceholderTokenName_ThrowsCompileError()
    {
        AgateTable table = AgateTables.Create(["a"], [new AgateText()], ["b"]);

        SqlCompileException error = Assert.ThrowsExactly<SqlCompileException>(
            () => AgateSqlCreateStatement.Create(table, new AgateSqlTableOptions("a__[POSTCOMPILE_b") { Dialect = "oracle" }));

        Assert.AreEqual("Identifier 'a__[POSTCOMPILE_b' contains '__[POSTCOMPILE_', which is reserved for SQLAlchemy placeholder tokens", error.Message);
    }

    /// <summary>A null name is refused.</summary>
    [TestMethod]
    public void RequiresQuotes_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => SqlDialectRegistry.Oracle.Preparer.RequiresQuotes(null!));
    }

    /// <summary>One value of each type agate-sql maps.</summary>
    private static object?[] Values() =>
        ["abc", AgateTables.Number("1.25"), true, new PythonDate(new DateOnly(2020, 1, 2)), new PythonDateTime(new DateTime(2020, 1, 2, 3, 4, 5), null), new PythonTimeDelta(0, 3723, 0)];

    /// <summary>A table with a column of each type agate-sql maps.</summary>
    private static AgateTable EveryType(params object?[][] rows) => AgateTables.Create(
        ["text", "num", "flag", "day", "at", "took"],
        [new AgateText(), new AgateNumber(), new AgateBoolean(), new AgateDate(), new AgateDateTime(), new AgateTimeDelta()],
        rows);
}

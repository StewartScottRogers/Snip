using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.Agatesql.Compiling;
using Snip.Csvkit.Agatesql.Schema;
using Snip.Csvkit.Agatesql.Tables;

namespace Snip.Csvkit.Agatesql.Dialects.Mysql;

/// <summary>
/// Pins SQLAlchemy 2.1.10's <c>mysql</c> dialect (<c>dialects/mysql/base.py</c>) for agate-sql's tables. Every expected
/// statement and quoted name was measured from csvkit 2.2.0's <c>csvsql -i mysql</c> (ADR-0195's container) on 2026-12-22,
/// unless a test says otherwise.
/// </summary>
[TestClass]
public sealed class MysqlDialectTests
{
    /// <summary>Registered as <c>mysql</c>, with the 278 words of <c>RESERVED_WORDS_MYSQL</c> (<c>reserved_words.py</c> lines 291-570).</summary>
    [TestMethod]
    public void Mysql_Registered_UsesMysqlsReservedWords()
    {
        SqlDialect dialect = SqlDialectRegistry.Load("mysql");

        Assert.AreSame(SqlDialectRegistry.Mysql, dialect);
        Assert.HasCount(278, MysqlReservedWords.Words);
        Assert.AreSame(MysqlReservedWords.Words, dialect.Preparer.ReservedWords);
    }

    /// <summary>
    /// Every agate type with no None in its column: Text <c>VARCHAR</c> of the longest value (agatesql/table.py lines
    /// 199-210), Number <c>DECIMAL(38, scale)</c> (lines 215-225), Boolean <c>BOOL</c> (base.py lines 2701-2702), Date
    /// <c>DATE</c>, DateTime always nullable and so <c>TIMESTAMP NULL</c> (lines 2065-2075), TimeDelta <c>DATETIME</c>.
    /// </summary>
    [TestMethod]
    public void Create_EveryTypeWithoutNulls_WritesMysqlText()
    {
        AgateTable table = EveryType(
            ["abc", AgateTables.Number("1.25"), true, new PythonDate(new DateOnly(2020, 1, 2)), new PythonDateTime(new DateTime(2020, 1, 2, 3, 4, 5), null), new PythonTimeDelta(0, 3723, 0)]);

        string statement = AgateSqlCreateStatement.Create(table, new AgateSqlTableOptions("n") { Dialect = "mysql" });

        Assert.AreEqual(
            "CREATE TABLE n (\n\ttext VARCHAR(3) NOT NULL, \n\tnum DECIMAL(38, 2) NOT NULL, \n\tflag BOOL NOT NULL, \n\tday DATE NOT NULL, \n\tat TIMESTAMP NULL, \n\ttook DATETIME NOT NULL\n);",
            statement);
    }

    /// <summary>A None in every column: only the <c>TIMESTAMP</c> says <c>NULL</c>, not the interval's <c>DATETIME</c>.</summary>
    [TestMethod]
    public void Create_EveryTypeWithNulls_WritesNullForTimestampOnly()
    {
        AgateTable table = EveryType(
            ["abc", AgateTables.Number("1.25"), true, new PythonDate(new DateOnly(2020, 1, 2)), new PythonDateTime(new DateTime(2020, 1, 2, 3, 4, 5), null), new PythonTimeDelta(0, 3723, 0)],
            [null, null, null, null, null, null]);

        string statement = AgateSqlCreateStatement.Create(table, new AgateSqlTableOptions("n") { Dialect = "mysql" });

        Assert.AreEqual(
            "CREATE TABLE n (\n\ttext VARCHAR(3), \n\tnum DECIMAL(38, 2), \n\tflag BOOL, \n\tday DATE, \n\tat TIMESTAMP NULL, \n\ttook DATETIME\n);",
            statement);
    }

    /// <summary>A text column longer than 21,844 characters is <c>TEXT</c>, and one of that length still <c>VARCHAR</c> (agatesql/table.py lines 203-210).</summary>
    [TestMethod]
    [DataRow(21844, "VARCHAR(21844)")]
    [DataRow(21845, "TEXT")]
    [DataRow(0, "VARCHAR(1)")]
    public void Create_TextLength_ChoosesVarcharOrText(int length, string expected)
    {
        AgateTable table = AgateTables.Create(["a"], [new AgateText()], [new string('x', length)]);

        string statement = AgateSqlCreateStatement.Create(table, new AgateSqlTableOptions("t") { Dialect = "mysql" });

        Assert.AreEqual($"CREATE TABLE t (\n\ta {expected} NOT NULL\n);", statement);
    }

    /// <summary><c>--no-constraints</c> gives text no length, which MySQL's <c>VARCHAR</c> refuses (base.py lines 2608-2611): csvsql exits 1 with this message.</summary>
    [TestMethod]
    public void Create_NoConstraintsText_ThrowsCompileErrorNamingColumn()
    {
        AgateTable table = AgateTables.Create(["text"], [new AgateText()], ["abc"]);

        SqlCompileException error = Assert.ThrowsExactly<SqlCompileException>(
            () => AgateSqlCreateStatement.Create(table, new AgateSqlTableOptions("t") { Dialect = "mysql", Constraints = false }));

        Assert.AreEqual("CompileError", error.TypeName);
        Assert.AreEqual("(in table 't', column 'text'): VARCHAR requires a length on dialect mysql", error.Message);
    }

    /// <summary>
    /// <c>--db-schema My%s --tables select --unique-constraint order,text</c>: each name quoted by itself, and no
    /// <c>ENGINE</c> or other option after the closing parenthesis (<c>post_create_table</c>, lines 2118-2200).
    /// </summary>
    [TestMethod]
    public void Create_SchemaTableAndUniqueConstraint_QuotesEachName()
    {
        AgateTable table = AgateTables.Create(["text", "order"], [new AgateText(), new AgateNumber()], ["abcde", AgateTables.Number("1.25")]);

        string statement = AgateSqlCreateStatement.Create(
            table,
            new AgateSqlTableOptions("select") { Dialect = "mysql", DbSchema = "My%s", UniqueConstraint = ["order", "text"] });

        Assert.AreEqual(
            "CREATE TABLE `My%%s`.`select` (\n\ttext VARCHAR(5) NOT NULL, \n\t`order` DECIMAL(38, 2) NOT NULL, \n\tUNIQUE (`order`, text)\n);",
            statement);
    }

    /// <summary>
    /// Reserved words, mixed case, a leading digit and punctuation are quoted with backticks (base.py lines 2710-2721), a
    /// backtick doubled, and <c>%</c> doubled as for the <c>format</c> parameter style (<c>sql/compiler.py</c> lines
    /// 8268-8278); words only another dialect reserves are not quoted.
    /// </summary>
    [TestMethod]
    [DataRow("order", "`order`")]
    [DataRow("rank", "`rank`")]
    [DataRow("empty", "`empty`")]
    [DataRow("key", "`key`")]
    [DataRow("index", "`index`")]
    [DataRow("values", "`values`")]
    [DataRow("system", "`system`")]
    [DataRow("long", "`long`")]
    [DataRow("Big Name", "`Big Name`")]
    [DataRow("1st", "`1st`")]
    [DataRow("perc%t", "`perc%%t`")]
    [DataRow("back`tick", "`back``tick`")]
    [DataRow("q\"uote", "`q\"uote`")]
    [DataRow("user", "user")]
    [DataRow("returning", "returning")]
    [DataRow("do", "do")]
    [DataRow("off", "off")]
    public void Quote_Names_FollowMysqlsRules(string name, string expected)
    {
        Assert.AreEqual(expected, SqlDialectRegistry.Mysql.Preparer.Quote(name));
    }

    /// <summary>
    /// <c>VARCHAR(%d)</c> (lines 2605-2607) writes a zero length and a decimal's integer value, measured from SQLAlchemy
    /// 2.1.10's compiler; csvsql itself never gives a length below 1.
    /// </summary>
    [TestMethod]
    [DataRow("0", "VARCHAR(0)")]
    [DataRow("-0", "VARCHAR(0)")]
    [DataRow("1E+3", "VARCHAR(1000)")]
    public void VisitVarchar_IntegralDecimal_WritesInteger(string length, string expected)
    {
        Assert.AreEqual(expected, new MysqlTypeCompiler().VisitVarchar(new SqlVarcharType(PythonDecimal.Parse(length))));
    }

    /// <summary>A <c>TIMESTAMP</c> that is NOT NULL has no <c>NULL</c>, measured from SQLAlchemy 2.1.10's compiler; agate-sql never makes one.</summary>
    [TestMethod]
    public void CompileCreateTable_TimestampNotNull_WritesNotNullOnly()
    {
        SqlTable table = new("t", null, [new SqlColumn("c", new SqlTimestampType(), Nullable: false)], []);

        string text = SqlDialectRegistry.Mysql.CompileCreateTable(table);

        Assert.AreEqual("\nCREATE TABLE t (\n\tc TIMESTAMP NOT NULL\n)\n\n", text);
    }

    /// <summary>A null type is refused.</summary>
    [TestMethod]
    public void VisitVarchar_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new MysqlTypeCompiler().VisitVarchar(null!));
    }

    /// <summary>A table with a column of each type agate-sql maps.</summary>
    private static AgateTable EveryType(params object?[][] rows) => AgateTables.Create(
        ["text", "num", "flag", "day", "at", "took"],
        [new AgateText(), new AgateNumber(), new AgateBoolean(), new AgateDate(), new AgateDateTime(), new AgateTimeDelta()],
        rows);
}

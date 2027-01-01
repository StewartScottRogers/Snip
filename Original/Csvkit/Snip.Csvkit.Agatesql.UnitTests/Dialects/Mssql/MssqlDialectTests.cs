using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.Agatesql.Compiling;
using Snip.Csvkit.Agatesql.Schema;
using Snip.Csvkit.Agatesql.Tables;

namespace Snip.Csvkit.Agatesql.Dialects.Mssql;

/// <summary>
/// Pins SQLAlchemy 2.1.10's <c>mssql</c> dialect (<c>dialects/mssql/base.py</c>) for agate-sql's tables. Every expected
/// statement, quoted name and error was measured from csvkit 2.2.0's <c>csvsql -i mssql</c> (ADR-0195's container) on
/// 2026-12-27, unless a test says otherwise.
/// </summary>
[TestClass]
public sealed class MssqlDialectTests
{
    /// <summary>Registered as <c>mssql</c>, with the 180 words of <c>RESERVED_WORDS</c> (base.py lines 1033-1214).</summary>
    [TestMethod]
    public void Mssql_Registered_UsesSqlServersReservedWords()
    {
        SqlDialect dialect = SqlDialectRegistry.Load("mssql");

        Assert.AreSame(SqlDialectRegistry.Mssql, dialect);
        Assert.HasCount(180, MssqlReservedWords.Words);
        Assert.AreSame(MssqlReservedWords.Words, dialect.Preparer.ReservedWords);
    }

    /// <summary>
    /// Every agate type with no None in its column: Text <c>VARCHAR(max)</c> (base.py lines 1767-1768), Number
    /// <c>DECIMAL(38, scale)</c> (agatesql/table.py lines 215-225), Boolean <c>BIT</c> (lines 33-35), DateTime
    /// <c>DATETIME</c> (lines 29-31) and always nullable, TimeDelta <c>DATETIME</c>; each column says <c>NULL</c> or
    /// <c>NOT NULL</c> (base.py lines 2626-2637).
    /// </summary>
    [TestMethod]
    public void Create_EveryTypeWithoutNulls_WritesSqlServerText()
    {
        string statement = Create(EveryType(Values()), new AgateSqlTableOptions("n") { Dialect = "mssql" });

        Assert.AreEqual(
            "CREATE TABLE n (\n\ttext VARCHAR(max) NOT NULL, \n\tnum DECIMAL(38, 2) NOT NULL, \n\tflag BIT NOT NULL, \n\tday DATE NOT NULL, \n\tat DATETIME NULL, \n\ttook DATETIME NOT NULL\n);",
            statement);
    }

    /// <summary>A None in every column, and <c>--no-constraints</c>, which also leaves the number no precision.</summary>
    [TestMethod]
    [DataRow(true, "DECIMAL(38, 2)")]
    [DataRow(false, "DECIMAL")]
    public void Create_EveryTypeWithNulls_WritesNull(bool constraints, string number)
    {
        AgateTable table = EveryType(Values(), [null, null, null, null, null, null]);

        string statement = Create(table, new AgateSqlTableOptions("n") { Dialect = "mssql", Constraints = constraints });

        Assert.AreEqual(
            $"CREATE TABLE n (\n\ttext VARCHAR(max) NULL, \n\tnum {number} NULL, \n\tflag BIT NULL, \n\tday DATE NULL, \n\tat DATETIME NULL, \n\ttook DATETIME NULL\n);",
            statement);
    }

    /// <summary>A length is written as the generic compiler writes it, and none or zero is <c>max</c> (base.py lines 1678-1695, 1767-1768); agate-sql gives <c>mssql</c> no length, so these are pinned from source.</summary>
    [TestMethod]
    [DataRow(null, "VARCHAR(max)")]
    [DataRow("0", "VARCHAR(max)")]
    [DataRow("12", "VARCHAR(12)")]
    public void VisitVarchar_Length_WritesItOrMax(string? length, string expected)
    {
        SqlVarcharType type = new(length is null ? null : PythonDecimal.Parse(length));

        Assert.AreEqual(expected, new MssqlTypeCompiler().VisitVarchar(type));
    }

    /// <summary>
    /// Reserved words, mixed case, a leading digit or <c>$</c> and punctuation go in square brackets with <c>]</c>
    /// doubled and <c>%</c> not (base.py lines 2916-2931); a leading <c>_</c> and words only another dialect reserves do not.
    /// </summary>
    [TestMethod]
    [DataRow("order", "[order]")]
    [DataRow("user", "[user]")]
    [DataRow("identity", "[identity]")]
    [DataRow("top", "[top]")]
    [DataRow("Big Name", "[Big Name]")]
    [DataRow("1st", "[1st]")]
    [DataRow("$d", "[$d]")]
    [DataRow("UPPER", "[UPPER]")]
    [DataRow("caf\u00E9", "[caf\u00E9]")]
    [DataRow("br]k", "[br]]k]")]
    [DataRow("br[k", "[br[k]")]
    [DataRow("x y]--", "[x y]]--]")]
    [DataRow("q\"uote", "[q\"uote]")]
    [DataRow("back`tick", "[back`tick]")]
    [DataRow("back\\slash", "[back\\slash]")]
    [DataRow("new\nline", "[new\nline]")]
    [DataRow("perc%t", "[perc%t]")]
    [DataRow("semi;drop", "[semi;drop]")]
    [DataRow("a.b", "[a.b]")]
    [DataRow("_lead", "_lead")]
    [DataRow("a$b", "a$b")]
    [DataRow("level", "level")]
    [DataRow("comment", "comment")]
    public void Quote_Names_FollowSqlServersRules(string name, string expected)
    {
        Assert.AreEqual(expected, SqlDialectRegistry.Mssql.Preparer.Quote(name));
    }

    /// <summary>
    /// <c>--db-schema</c> is read as <c>database.owner</c> (<c>quote_schema</c> and <c>_schema_elements</c>, base.py lines
    /// 2933-2943 and 3028-3083).
    /// </summary>
    [TestMethod]
    [DataRow("My%s", "[My%s]")]
    [DataRow("dbo", "dbo")]
    [DataRow("a.b", "a.b")]
    [DataRow("Ab.Cd", "[Ab].[Cd]")]
    [DataRow("order.user", "[order].[user]")]
    [DataRow("a.b.c", "[a.b].c")]
    [DataRow("[a.b].c", "[a.b].c")]
    [DataRow("[x]", "x")]
    [DataRow("[a].[b]", "a.b")]
    [DataRow(".", "")]
    [DataRow("..", "")]
    [DataRow("[]", "")]
    [DataRow("]", "")]
    [DataRow("a.", "a")]
    [DataRow(".a", "a")]
    [DataRow("[].a", "a")]
    [DataRow("a.[]", "a")]
    [DataRow("a..", "a.[]")]
    [DataRow("a..b", "[a.].b")]
    [DataRow("a[.].b", "[a.].b")]
    [DataRow("x]y", "xy")]
    [DataRow("x[y", "xy")]
    [DataRow("[a]]b].c", "ab.c")]
    [DataRow("a]b[c.d", "[abc.d]")]
    [DataRow("[a]b[c].d", "abc.d")]
    [DataRow("a.[b].c", "[a.[b].c")]
    [DataRow(" ", "[ ]")]
    [DataRow("__[POSTCOMPILE_x]", "[__POSTCOMPILE_x]")]
    [DataRow("x.__[SCHEMA_y", "x.[__SCHEMA_y]")]
    [DataRow("a]\n[b.c", "[a\nb.c]")]
    public void QuoteSchema_DatabaseAndOwner_QuotesEachPart(string schema, string expected)
    {
        Assert.AreEqual(expected, SqlDialectRegistry.Mssql.Preparer.QuoteSchema(schema));
    }

    /// <summary>
    /// A database part with <c>]</c> before <c>[</c> inside it, on its first line, is written unquoted (base.py lines
    /// 3069-3073), so that <c>--db-schema</c>'s text reaches the statement as it was given, as SQLAlchemy writes it.
    /// </summary>
    [TestMethod]
    [DataRow("[a].[b].c", "[a].[b].c")]
    [DataRow("[a].[b].[c]", "[a].[b].c")]
    [DataRow("[a]].[[b].c", "[a].[b].c")]
    [DataRow("[a].[b.c].d", "[a].[b.c].d")]
    [DataRow("[a].x y;--.[c].d", "[a].x y;--.[c].d")]
    [DataRow("[a].[__[SCHEMA_q].c", "[a].[__SCHEMA_q].c")]
    [DataRow("[a].[\nb].c", "[a].[\nb].c")]
    [DataRow("[a].[b\n].c", "[a].[b\n].c")]
    [DataRow("[a\n].[b].c", "[a\n]].[b].c")]
    public void QuoteSchema_BracketedDatabaseParts_WritesThemAsGiven(string schema, string expected)
    {
        Assert.AreEqual(expected, SqlDialectRegistry.Mssql.Preparer.QuoteSchema(schema));
    }

    /// <summary>A schema that starts as a schema-translate token is quoted whole, which refuses it (base.py lines 3037-3038).</summary>
    [TestMethod]
    [DataRow("__[SCHEMA_")]
    [DataRow("__[SCHEMA_x].y")]
    public void QuoteSchema_SchemaToken_ThrowsCompileError(string schema)
    {
        SqlCompileException error = Assert.ThrowsExactly<SqlCompileException>(() => SqlDialectRegistry.Mssql.Preparer.QuoteSchema(schema));

        Assert.AreEqual($"Identifier '{schema}' contains '__[SCHEMA_', which is reserved for SQLAlchemy placeholder tokens", error.Message);
    }

    /// <summary><c>--tables 'Big ]Name[' --db-schema a.b --unique-constraint _lead,br]k</c>: each name quoted by itself.</summary>
    [TestMethod]
    public void Create_SchemaTableAndUniqueConstraint_QuotesEachName()
    {
        AgateTable table = AgateTables.Create(["_lead", "br]k"], [new AgateText(), new AgateText()], ["a", "b"]);

        string statement = Create(
            table,
            new AgateSqlTableOptions("Big ]Name[") { Dialect = "mssql", DbSchema = "a.b", UniqueConstraint = ["_lead", "br]k"] });

        Assert.AreEqual(
            "CREATE TABLE a.b.[Big ]]Name[] (\n\t_lead VARCHAR(max) NOT NULL, \n\t[br]]k] VARCHAR(max) NOT NULL, \n\tUNIQUE (_lead, [br]]k])\n);",
            statement);
    }

    /// <summary>Null arguments are refused.</summary>
    [TestMethod]
    public void QuoteSchemaAndVisitVarchar_Null_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => SqlDialectRegistry.Mssql.Preparer.QuoteSchema(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => new MssqlTypeCompiler().VisitVarchar(null!));
    }

    private static string Create(AgateTable table, AgateSqlTableOptions options) => AgateSqlCreateStatement.Create(table, options);

    /// <summary>One value of each type agate-sql maps.</summary>
    private static object?[] Values() =>
        ["abc", AgateTables.Number("1.25"), true, new PythonDate(new DateOnly(2020, 1, 2)), new PythonDateTime(new DateTime(2020, 1, 2, 3, 4, 5), null), new PythonTimeDelta(0, 3723, 0)];

    /// <summary>A table with a column of each type agate-sql maps.</summary>
    private static AgateTable EveryType(params object?[][] rows) => AgateTables.Create(
        ["text", "num", "flag", "day", "at", "took"],
        [new AgateText(), new AgateNumber(), new AgateBoolean(), new AgateDate(), new AgateDateTime(), new AgateTimeDelta()],
        rows);
}

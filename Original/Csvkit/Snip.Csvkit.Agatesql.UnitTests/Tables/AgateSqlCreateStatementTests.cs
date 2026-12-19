using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.Agatesql.Compiling;

namespace Snip.Csvkit.Agatesql.Tables;

/// <summary>
/// Pins the text of agate-sql 0.7.3's <c>to_sql_create_statement</c> (<c>agatesql/table.py</c> lines 313-337) as
/// SQLAlchemy 2.1.10 compiles it: <c>visit_create_table</c> (<c>sql/compiler.py</c> lines 7295-7345) opens with
/// <c>CREATE TABLE name (</c>, writes each column after <c>\n\t</c>, joins them with <c>, \n</c> (so every line but
/// the last ends in a comma and a space), closes with <c>\n)</c>; agate-sql strips the result and adds <c>;</c>.
/// </summary>
[TestClass]
public sealed class AgateSqlCreateStatementTests
{
    /// <summary>
    /// The sqlite form of csvkit 2.2.0's <c>test_create_table</c> (<c>tests/test_utilities/test_csvsql.py</c> lines
    /// 84-98, which pins the default dialect): Number is <c>FLOAT</c> on sqlite (table.py line 39), Text
    /// <c>VARCHAR</c> with no length (lines 26, 199), Boolean <c>BOOLEAN</c>, Date <c>DATE</c>, DateTime
    /// <c>TIMESTAMP</c> and never NOT NULL (lines 188-189, 229), and TimeDelta's <c>Interval</c> <c>DATETIME</c>
    /// (<c>compiler.py</c> lines 8085-8088, 7914-7915). A column with no None is NOT NULL (line 230).
    /// </summary>
    [TestMethod]
    public void Create_SqliteEveryColumnType_WritesSqlAlchemysText()
    {
        AgateTable table = AgateTables.TestfixedConverted();

        string statement = AgateSqlCreateStatement.Create(table, new AgateSqlTableOptions("foo") { Dialect = "sqlite" });

        Assert.AreEqual(
            "CREATE TABLE foo (\n\ttext VARCHAR NOT NULL, \n\tdate DATE, \n\tinteger FLOAT, \n\tboolean BOOLEAN, \n\tfloat FLOAT, \n\ttime DATETIME, \n\tdatetime TIMESTAMP, \n\tempty_column BOOLEAN\n);",
            statement);
    }

    /// <summary>csvkit's own <c>test_create_table</c> (test_csvsql.py lines 84-98), with no <c>--dialect</c>: Number is <c>DECIMAL</c>.</summary>
    [TestMethod]
    public void Create_NoDialect_WritesCsvkitsPinnedText()
    {
        AgateTable table = AgateTables.TestfixedConverted();

        string statement = AgateSqlCreateStatement.Create(table, new AgateSqlTableOptions("foo"));

        Assert.AreEqual(
            "CREATE TABLE foo (\n\ttext VARCHAR NOT NULL, \n\tdate DATE, \n\tinteger DECIMAL, \n\tboolean BOOLEAN, \n\tfloat DECIMAL, \n\ttime DATETIME, \n\tdatetime TIMESTAMP, \n\tempty_column BOOLEAN\n);",
            statement);
    }

    /// <summary>agate-sql's <c>test_to_sql_create_statement</c> (tests/test_agatesql.py lines 95-104), with no dialect.</summary>
    [TestMethod]
    public void Create_AgateSqlTestTableNoDialect_WritesAgateSqlsPinnedText()
    {
        AgateTable table = AgateTables.AgateSqlTestTable();

        string statement = AgateSqlCreateStatement.Create(table, new AgateSqlTableOptions("test_table"));

        Assert.AreEqual(
            "CREATE TABLE test_table (\n\tnumber DECIMAL, \n\ttextcol VARCHAR NOT NULL, \n\tboolean BOOLEAN, \n\tdate DATE, \n\tdatetime TIMESTAMP\n);",
            statement);
    }

    /// <summary>
    /// Every column NOT NULL but the DateTime, which agate-sql never makes NOT NULL (table.py lines 227-230), on sqlite:
    /// csvkit's <c>examples/dummy.csv</c> gives <c>a BOOLEAN NOT NULL</c> (test_csvsql.py lines 70-76).
    /// </summary>
    [TestMethod]
    public void Create_SqliteNoNulls_WritesNotNullButForDateTime()
    {
        AgateTable table = AgateTables.Create(
            ["a", "b", "c", "d", "e", "f"],
            [new AgateBoolean(), new AgateNumber(), new AgateText(), new AgateDate(), new AgateDateTime(), new AgateTimeDelta()],
            [true, AgateTables.Number("2"), "x", new PythonDate(new DateOnly(2020, 1, 2)), new PythonDateTime(new DateTime(2020, 1, 2, 3, 4, 5), null), new PythonTimeDelta(0, 1, 0)]);

        string statement = AgateSqlCreateStatement.Create(table, new AgateSqlTableOptions("dummy") { Dialect = "sqlite" });

        Assert.AreEqual(
            "CREATE TABLE dummy (\n\ta BOOLEAN NOT NULL, \n\tb FLOAT NOT NULL, \n\tc VARCHAR NOT NULL, \n\td DATE NOT NULL, \n\te TIMESTAMP, \n\tf DATETIME NOT NULL\n);",
            statement);
    }

    /// <summary>
    /// <c>--no-constraints</c> (<c>constraints=False</c>): no column is NOT NULL (table.py line 198); agate-sql's
    /// <c>test_to_sql_create_statement_no_constraints</c> (test_agatesql.py lines 106-115), here on sqlite.
    /// </summary>
    [TestMethod]
    public void Create_SqliteNoConstraints_WritesNoNotNull()
    {
        AgateTable table = AgateTables.AgateSqlTestTable();

        string statement = AgateSqlCreateStatement.Create(table, new AgateSqlTableOptions("test_table") { Dialect = "sqlite", Constraints = false });

        Assert.AreEqual(
            "CREATE TABLE test_table (\n\tnumber FLOAT, \n\ttextcol VARCHAR, \n\tboolean BOOLEAN, \n\tdate DATE, \n\tdatetime TIMESTAMP\n);",
            statement);
    }

    /// <summary>
    /// <c>--unique-constraint number,textcol</c>: one more line, <c>UNIQUE (number, textcol)</c> (table.py lines 235-236;
    /// compiler.py lines 7336-7341, 7783-7790); agate-sql's <c>test_to_sql_create_statement_unique_constraint</c>
    /// (test_agatesql.py lines 117-127), here on sqlite.
    /// </summary>
    [TestMethod]
    public void Create_SqliteUniqueConstraint_AddsUniqueLine()
    {
        AgateTable table = AgateTables.AgateSqlTestTable();

        string statement = AgateSqlCreateStatement.Create(table, new AgateSqlTableOptions("test_table") { Dialect = "sqlite", UniqueConstraint = ["number", "textcol"] });

        Assert.AreEqual(
            "CREATE TABLE test_table (\n\tnumber FLOAT, \n\ttextcol VARCHAR NOT NULL, \n\tboolean BOOLEAN, \n\tdate DATE, \n\tdatetime TIMESTAMP, \n\tUNIQUE (number, textcol)\n);",
            statement);
    }

    /// <summary><c>--unique-constraint</c> survives <c>--no-constraints</c>: agate-sql adds it outside the <c>if constraints:</c> block (table.py lines 235-236).</summary>
    [TestMethod]
    public void Create_SqliteUniqueConstraintWithoutConstraints_StillAddsUniqueLine()
    {
        AgateTable table = AgateTables.Create(["a"], [new AgateNumber()], [AgateTables.Number("1")]);

        string statement = AgateSqlCreateStatement.Create(table, new AgateSqlTableOptions("t") { Dialect = "sqlite", Constraints = false, UniqueConstraint = ["a"] });

        Assert.AreEqual("CREATE TABLE t (\n\ta FLOAT, \n\tUNIQUE (a)\n);", statement);
    }

    /// <summary>
    /// <c>--db-schema</c>: the table is written <c>schema.name</c> (<c>format_table</c>, compiler.py lines 8508-8526), as
    /// agate-sql's <c>test_to_sql_create_statement_with_schema</c> shows (<c>test_schema.test_table</c>, line 133).
    /// </summary>
    [TestMethod]
    public void Create_SqliteDbSchema_PrefixesSchema()
    {
        AgateTable table = AgateTables.Create(["a"], [new AgateNumber()], [AgateTables.Number("1")]);

        string statement = AgateSqlCreateStatement.Create(table, new AgateSqlTableOptions("test_table") { Dialect = "sqlite", DbSchema = "test_schema" });

        Assert.AreEqual("CREATE TABLE test_schema.test_table (\n\ta FLOAT NOT NULL\n);", statement);
    }

    /// <summary>An empty <c>--db-schema</c> is falsy, so no schema is written (compiler.py line 8524).</summary>
    [TestMethod]
    public void Create_SqliteEmptyDbSchema_WritesNoSchema()
    {
        AgateTable table = AgateTables.Create(["a"], [new AgateNumber()], [AgateTables.Number("1")]);

        string statement = AgateSqlCreateStatement.Create(table, new AgateSqlTableOptions("t") { Dialect = "sqlite", DbSchema = string.Empty });

        Assert.AreEqual("CREATE TABLE t (\n\ta FLOAT NOT NULL\n);", statement);
    }

    /// <summary>A schema and table name that need quotes are each quoted (<c>quote_schema</c>, <c>quote</c>).</summary>
    [TestMethod]
    public void Create_SqliteSchemaAndTableNeedingQuotes_QuotesEach()
    {
        AgateTable table = AgateTables.Create(["a"], [new AgateNumber()], [AgateTables.Number("1")]);

        string statement = AgateSqlCreateStatement.Create(table, new AgateSqlTableOptions("My Table") { Dialect = "sqlite", DbSchema = "main" });

        Assert.AreEqual("CREATE TABLE main.\"My Table\" (\n\ta FLOAT NOT NULL\n);", statement);
    }

    /// <summary>
    /// <c>--min-col-len</c> and <c>--col-len-multiplier</c> change nothing on sqlite: <c>to_sql_create_statement</c> does
    /// not pass them (table.py lines 329-330), and only <c>ingres</c> and <c>mysql</c> give text a length (line 199).
    /// </summary>
    [TestMethod]
    public void Create_SqliteMinColLenAndMultiplier_WritesVarcharWithoutLength()
    {
        AgateTable table = AgateTables.Create(["name"], [new AgateText()], ["abc"]);

        string statement = AgateSqlCreateStatement.Create(table, new AgateSqlTableOptions("t") { Dialect = "sqlite", MinColLen = 10, ColLenMultiplier = 3 });

        Assert.AreEqual("CREATE TABLE t (\n\tname VARCHAR NOT NULL\n);", statement);
    }

    /// <summary>A table with no columns: <c>(</c> and <c>\n)</c> with nothing between.</summary>
    [TestMethod]
    public void Create_SqliteNoColumns_WritesEmptyParentheses()
    {
        AgateTable table = AgateTables.Create([], []);

        string statement = AgateSqlCreateStatement.Create(table, new AgateSqlTableOptions("t") { Dialect = "sqlite" });

        Assert.AreEqual("CREATE TABLE t (\n);", statement);
    }

    /// <summary>A sqlite reserved word as a column name is quoted; <c>key</c> is reserved on sqlite but not in the generic list.</summary>
    [TestMethod]
    public void Create_SqliteReservedColumnName_QuotesIt()
    {
        AgateTable table = AgateTables.Create(["key"], [new AgateText()], ["x"]);

        string sqlite = AgateSqlCreateStatement.Create(table, new AgateSqlTableOptions("t") { Dialect = "sqlite" });
        string generic = AgateSqlCreateStatement.Create(table, new AgateSqlTableOptions("t"));

        Assert.AreEqual("CREATE TABLE t (\n\t\"key\" VARCHAR NOT NULL\n);", sqlite);
        Assert.AreEqual("CREATE TABLE t (\n\tkey VARCHAR NOT NULL\n);", generic);
    }

    /// <summary>A dialect no file registered fails as SQLAlchemy's registry does.</summary>
    [TestMethod]
    public void Create_UnknownDialect_ThrowsNoSuchModuleError()
    {
        AgateTable table = AgateTables.Create(["a"], [new AgateNumber()], [AgateTables.Number("1")]);

        PythonException error = Assert.ThrowsExactly<PythonException>(() => AgateSqlCreateStatement.Create(table, new AgateSqlTableOptions("t") { Dialect = "nosuch" }));

        Assert.AreEqual("NoSuchModuleError", error.TypeName);
        Assert.AreEqual("Can't load plugin: sqlalchemy.dialects:nosuch", error.Message);
    }

    /// <summary>A column named with a SQLAlchemy placeholder token fails, naming the table and column (compiler.py lines 7331-7334, 285-295).</summary>
    [TestMethod]
    public void Create_ColumnWithPlaceholderToken_ThrowsCompileErrorNamingColumn()
    {
        AgateTable table = AgateTables.Create(["__[POSTCOMPILE_x"], [new AgateText()], ["x"]);

        SqlCompileException error = Assert.ThrowsExactly<SqlCompileException>(() => AgateSqlCreateStatement.Create(table, new AgateSqlTableOptions("t") { Dialect = "sqlite" }));

        Assert.AreEqual("CompileError", error.TypeName);
        Assert.AreEqual(
            "(in table 't', column '__[POSTCOMPILE_x'): Identifier '__[POSTCOMPILE_x' contains '__[POSTCOMPILE_', which is reserved for SQLAlchemy placeholder tokens",
            error.Message);
    }

    /// <summary>A null options argument is refused.</summary>
    [TestMethod]
    public void Create_NullOptions_Throws()
    {
        AgateTable table = AgateTables.Create([], []);

        Assert.ThrowsExactly<ArgumentNullException>(() => AgateSqlCreateStatement.Create(table, null!));
    }
}

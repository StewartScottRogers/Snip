using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.UnitTests.Parsing.Expressions;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Expressions.ExpressionTrees;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Statements.StatementTrees;

namespace Snip.Csvkit.Sql.UnitTests.Parsing.Statements;

/// <summary>
/// CREATE TABLE (sqlite.org <c>lang_createtable.html</c>, SQLite 3.50.4): TEMP, IF NOT EXISTS, quoted and qualified
/// names, columns then table constraints, the AS SELECT form and the table options. Rows the page does not settle are
/// observed from the pinned sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlCreateTableParserTests
{
    private static readonly SqlColumnDefinition PlainA = new("a", "", []);

    [TestMethod]
    public void Parse_PlainTable_KeepsItsColumns()
    {
        SqlCreateTableStatement statement = ParseCreateTable("CREATE TABLE t(a, b TEXT)");

        SqlColumnDefinition b = new("b", "TEXT", []);
        Assert.AreEqual(new SqlCreateTableStatement(false, false, TableT, [PlainA, b], [], null, false, false) { Definition = "t(a, b TEXT)" }, statement);
    }

    [TestMethod]
    [DataRow("CREATE TEMP TABLE IF NOT EXISTS main.t(a)")]
    [DataRow("create temporary table if not exists main.t(a)")]
    public void Parse_TemporaryIfNotExistsQualified_KeepsEachPart(string sql)
    {
        SqlCreateTableStatement statement = ParseCreateTable(sql);

        Assert.AreEqual(new SqlCreateTableStatement(true, true, new SqlQualifiedName("main", "t"), [PlainA], [], null, false, false) { Definition = "t(a)" }, statement);
    }

    /// <summary>Observed: <c>CREATE TABLE 'x'('a' int, "b", [c], `d`)</c> names the table x and the columns a to d.</summary>
    [TestMethod]
    public void Parse_QuotedNames_LoseTheirQuotes()
    {
        SqlCreateTableStatement statement = ParseCreateTable("CREATE TABLE 'x'('a' int, \"b\", [c], `d`)");

        SqlColumnDefinition[] columns = [new("a", "int", []), new("b", "", []), new("c", "", []), new("d", "", [])];
        Assert.AreEqual(new SqlCreateTableStatement(false, false, new SqlQualifiedName(null, "x"), [.. columns], [], null, false, false) { Definition = "'x'('a' int, \"b\", [c], `d`)" }, statement);
    }

    [TestMethod]
    public void Parse_AsSelect_KeepsTheSelectAndNoColumns()
    {
        SqlCreateTableStatement statement = ParseCreateTable("CREATE TABLE t AS SELECT 1");

        Assert.AreEqual(new SqlCreateTableStatement(false, false, TableT, [], [], ExpressionTrees.Select(Integer("1"), "1"), false, false), statement);
    }

    [TestMethod]
    public void Parse_TableConstraintsAfterColumns_AreKeptInOrder()
    {
        SqlCreateTableStatement statement = ParseCreateTable(
            "CREATE TABLE t(a, b, CONSTRAINT pk PRIMARY KEY (a DESC, b COLLATE nocase) ON CONFLICT ABORT, UNIQUE (a, b), CHECK (a > b), FOREIGN KEY (a, b) REFERENCES u (x, y) ON DELETE CASCADE)");

        SqlTableConstraint[] constraints =
        [
            new SqlPrimaryKeyTableConstraint("pk", [new(Column("a"), SqlSortDirection.Descending), new(new SqlCollateExpression(Column("b"), "nocase"), SqlSortDirection.Ascending)], SqlConflictResolution.Abort),
            new SqlUniqueTableConstraint(null, [new(Column("a"), SqlSortDirection.Ascending), new(Column("b"), SqlSortDirection.Ascending)], null),
            new SqlCheckTableConstraint(null, Binary(SqlBinaryOperator.Greater, Column("a"), Column("b")), "a > b"),
            new SqlForeignKeyTableConstraint(null, ["a", "b"], new SqlForeignKeyReference("u", ["x", "y"])),
        ];
        Assert.AreEqual(new SqlList<SqlTableConstraint>(constraints), statement.Constraints);
        Assert.HasCount(2, statement.Columns);
    }

    /// <summary>Observed: what <c>sqlite_schema</c> keeps after <c>CREATE TABLE </c>.</summary>
    [TestMethod]
    [DataRow("CREATE TABLE main . t(a) /* c */ ;", "t(a)")]
    [DataRow("CREATE TABLE t(a)\n\n--x\n", "t(a)")]
    [DataRow("CREATE TABLE t(a text) strict  /*c*/ ;", "t(a text) strict  /*c*/ ")]
    [DataRow("CREATE TABLE t(a text) , strict ;", "t(a text) , strict ")]
    [DataRow("CREATE TABLE t(a primary key)without rowid", "t(a primary key)without rowid")]
    public void Parse_Definition_EndsWhereSqliteEndsIt(string sql, string expected)
    {
        SqlCreateTableStatement statement = ParseCreateTable(sql);

        Assert.AreEqual(expected, statement.Definition);
    }

    /// <summary>Observed: <c>(a, PRIMARY KEY (a) UNIQUE (a))</c> and <c>(a, CHECK (a) FOREIGN KEY (a) REFERENCES u)</c> parse.</summary>
    [TestMethod]
    public void Parse_TableConstraintsWithoutComma_AreEachKept()
    {
        SqlCreateTableStatement statement = ParseCreateTable("CREATE TABLE t(a, PRIMARY KEY (a) UNIQUE (a))");

        SqlTableConstraint[] constraints =
        [
            new SqlPrimaryKeyTableConstraint(null, [new(Column("a"), SqlSortDirection.Ascending)], null),
            new SqlUniqueTableConstraint(null, [new(Column("a"), SqlSortDirection.Ascending)], null),
        ];
        Assert.AreEqual(new SqlList<SqlTableConstraint>(constraints), statement.Constraints);
    }

    /// <summary>
    /// Observed: <c>CONSTRAINT c CHECK (a&lt;10) CHECK (a&lt;5)</c> reports either failure as c, while after
    /// <c>CONSTRAINT c UNIQUE (a),</c> the next CHECK is unnamed; a CONSTRAINT naming nothing parses.
    /// </summary>
    [TestMethod]
    public void Parse_ConstraintName_NamesEachConstraintUpToTheNextComma()
    {
        SqlCreateTableStatement statement = ParseCreateTable("CREATE TABLE t(a, CONSTRAINT c CHECK (a) CHECK (b), CONSTRAINT 'd' UNIQUE (a), CHECK (c), CONSTRAINT e)");

        SqlTableConstraint[] constraints =
        [
            new SqlCheckTableConstraint("c", Column("a"), "a"),
            new SqlCheckTableConstraint("c", Column("b"), "b"),
            new SqlUniqueTableConstraint("d", [new(Column("a"), SqlSortDirection.Ascending)], null),
            new SqlCheckTableConstraint(null, Column("c"), "c"),
        ];
        Assert.AreEqual(new SqlList<SqlTableConstraint>(constraints), statement.Constraints);
    }

    [TestMethod]
    [DataRow("CREATE TABLE t(a) WITHOUT ROWID", true, false)]
    [DataRow("CREATE TABLE t(a) StRiCt", false, true)]
    [DataRow("CREATE TABLE t(a) without rowid, strict", true, true)]
    [DataRow("CREATE TABLE t(a) STRICT, WITHOUT ROWID", true, true)]
    [DataRow("CREATE TABLE t(a) , strict", false, true)]
    public void Parse_TableOptions_AreKept(string sql, bool isWithoutRowId, bool isStrict)
    {
        SqlCreateTableStatement statement = ParseCreateTable(sql);

        Assert.AreEqual(isWithoutRowId, statement.IsWithoutRowId);
        Assert.AreEqual(isStrict, statement.IsStrict);
    }

    /// <summary>Observed from the pinned sqlite3 3.50.4 shell.</summary>
    [TestMethod]
    [DataRow("CREATE TABLE t(a) foo", "unknown table option: foo")]
    [DataRow("CREATE TABLE t(a) without foo", "unknown table option: foo")]
    [DataRow("CREATE TABLE t(a) rowid", "unknown table option: rowid")]
    [DataRow("CREATE TABLE t(a) without \"rowid\"", "unknown table option: \"rowid\"")]
    [DataRow("CREATE TABLE t(a) without 'rowid'", "unknown table option: 'rowid'")]
    [DataRow("CREATE TABLE t(a) 'strict'", "unknown table option: 'strict'")]
    [DataRow("CREATE TABLE t(a) without;", "near \";\": syntax error")]
    [DataRow("CREATE TABLE t(a) strict, ;", "near \";\": syntax error")]
    [DataRow("CREATE TABLE t(a) without rowid,;", "near \";\": syntax error")]
    [DataRow("CREATE TABLE t(a) ,;", "near \";\": syntax error")]
    [DataRow("CREATE TABLE t(a) strict strict", "near \"strict\": syntax error")]
    [DataRow("CREATE TABLE t(a, b) without rowid strict", "near \"strict\": syntax error")]
    public void Parse_BadTableOption_IsRefused(string sql, string message)
    {
        string error = StatementErrorOf(sql);

        Assert.AreEqual(message, error);
    }

    /// <summary>Observed from the pinned sqlite3 3.50.4 shell.</summary>
    [TestMethod]
    [DataRow("CREATE TABLE t;", "near \";\": syntax error")]
    [DataRow("CREATE TABLE t()", "near \")\": syntax error")]
    [DataRow("CREATE TABLE t(a,)", "near \")\": syntax error")]
    [DataRow("CREATE TABLE t(primary key(a))", "near \"primary\": syntax error")]
    [DataRow("CREATE TABLE t(a, primary key(a), b)", "near \"b\": syntax error")]
    [DataRow("CREATE TABLE t(a, constraint)", "near \")\": syntax error")]
    [DataRow("CREATE TABLE t(a, constraint c,)", "near \")\": syntax error")]
    [DataRow("CREATE TABLE t(a, unique (a),)", "near \")\": syntax error")]
    [DataRow("CREATE TABLE t(a) as select 1", "near \"as\": syntax error")]
    [DataRow("CREATE TABLE if t(a)", "near \"t\": syntax error")]
    [DataRow("CREATE TABLE if not t(a)", "near \"t\": syntax error")]
    [DataRow("CREATE TABLE if(a)", "near \"(\": syntax error")]
    [DataRow("CREATE TABLE t.u.v(a)", "near \".\": syntax error")]
    [DataRow("CREATE TABLE z as;", "near \";\": syntax error")]
    [DataRow("CREATE TABLE z as update t set a = 1", "near \"update\": syntax error")]
    [DataRow("CREATE TABLE z(a b . c)", "near \".\": syntax error")]
    [DataRow("CREATE TABLE t(a", "incomplete input")]
    public void Parse_Malformed_IsSqlitesSyntaxError(string sql, string message)
    {
        string error = StatementErrorOf(sql);

        Assert.AreEqual(message, error);
    }
}

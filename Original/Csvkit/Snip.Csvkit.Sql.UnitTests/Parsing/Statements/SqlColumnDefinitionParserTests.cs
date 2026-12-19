using Snip.Csvkit.Sql.Ast.Statements;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Expressions.ExpressionTrees;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Statements.StatementTrees;

namespace Snip.Csvkit.Sql.UnitTests.Parsing.Statements;

/// <summary>
/// A column definition (sqlite.org <c>syntax/column-def.html</c>, SQLite 3.50.4): its name, its type name as written,
/// and the naming of its constraints. Rows the page does not settle are observed from the pinned sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlColumnDefinitionParserTests
{
    [TestMethod]
    [DataRow("a", "")]
    [DataRow("a INTEGER", "INTEGER")]
    [DataRow("a varchar(+10)", "varchar(+10)")]
    [DataRow("a int(10, -2)", "int(10, -2)")]
    [DataRow("a int (-0x10)", "int (-0x10)")]
    [DataRow("a unsigned big int", "unsigned big int")]
    [DataRow("a 'my type' \"two\"", "'my type' \"two\"")]
    [DataRow("a int generated", "int generated")]
    [DataRow("a int generated always", "int generated always")]
    [DataRow("a key", "key")]
    public void Parse_TypeName_IsKeptAsWritten(string column, string typeName)
    {
        SqlColumnDefinition definition = ParseColumn(column);

        Assert.AreEqual(new SqlColumnDefinition("a", typeName, []), definition);
    }

    /// <summary>Observed: <c>"primary" "key"</c> is the column primary of type key.</summary>
    [TestMethod]
    public void Parse_QuotedNameAndType_AreANameAndAType()
    {
        SqlColumnDefinition definition = ParseColumn("\"primary\" \"key\"");

        Assert.AreEqual(new SqlColumnDefinition("primary", "\"key\"", []), definition);
    }

    /// <summary>
    /// Observed: <c>a int generated always as (1)</c> is generated (SQLite then refuses a table with no other column);
    /// the type takes GENERATED ALWAYS, and AS starts the constraint.
    /// </summary>
    [TestMethod]
    public void Parse_GeneratedAlwaysAfterAType_IsPartOfTheTypeThenAsIsTheConstraint()
    {
        SqlColumnDefinition definition = ParseColumn("a int generated always as (1)");

        Assert.AreEqual(new SqlColumnDefinition("a", "int generated always", [new SqlGeneratedColumnConstraint(null, Integer("1"), false)]), definition);
    }

    /// <summary>
    /// Observed: <c>a CONSTRAINT c CHECK (a&gt;0) CHECK (a&lt;10)</c> reports the second failure as c;
    /// <c>CONSTRAINT c CONSTRAINT d CHECK</c> as d; <c>a CONSTRAINT c</c> alone parses.
    /// </summary>
    [TestMethod]
    public void Parse_ConstraintName_NamesEveryLaterConstraintOfTheColumn()
    {
        SqlColumnDefinition definition = ParseColumn("a CONSTRAINT c CHECK (a) UNIQUE CONSTRAINT 'd' CONSTRAINT e NOT NULL CONSTRAINT f");

        SqlColumnConstraint[] constraints = [new SqlCheckColumnConstraint("c", Column("a"), "a"), new SqlUniqueColumnConstraint("c", null), new SqlNotNullColumnConstraint("e", null)];
        Assert.AreEqual(new SqlColumnDefinition("a", "", [.. constraints]), definition);
    }

    /// <summary>Observed: <c>(a CONSTRAINT c, b CHECK (b&lt;10))</c> reports the failure as <c>b&lt;10</c>, unnamed.</summary>
    [TestMethod]
    public void Parse_ConstraintName_DoesNotReachTheNextColumn()
    {
        SqlCreateTableStatement statement = ParseCreateTable("CREATE TABLE t(a CONSTRAINT c, b CHECK (b))");

        Assert.AreEqual(new SqlColumnDefinition("b", "", [new SqlCheckColumnConstraint(null, Column("b"), "b")]), statement.Columns[1]);
    }

    /// <summary>Observed from the pinned sqlite3 3.50.4 shell.</summary>
    [TestMethod]
    [DataRow("CREATE TABLE t(a constraint)", "near \")\": syntax error")]
    [DataRow("CREATE TABLE z(a int (1, 2, 3))", "near \",\": syntax error")]
    [DataRow("CREATE TABLE z(a int (x))", "near \"x\": syntax error")]
    [DataRow("CREATE TABLE z(a int ()", "near \")\": syntax error")]
    [DataRow("CREATE TABLE z(a b(1) c)", "near \"c\": syntax error")]
    public void Parse_Malformed_IsSqlitesSyntaxError(string sql, string message)
    {
        string error = StatementErrorOf(sql);

        Assert.AreEqual(message, error);
    }
}

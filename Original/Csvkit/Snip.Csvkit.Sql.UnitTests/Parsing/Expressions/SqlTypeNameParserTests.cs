using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Parsing.Expressions;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Expressions.ExpressionTrees;

namespace Snip.Csvkit.Sql.UnitTests.Parsing.Expressions;

/// <summary>
/// Type names (sqlite.org <c>syntax/type-name.html</c>, SQLite 3.50.4) and collating sequence names, both of which may
/// be 'strings' (observed in the pinned sqlite3 3.50.4 shell: <c>CAST('1' AS 'integer') + 1</c> is 2,
/// <c>'a' COLLATE 'nocase' = 'A'</c> is 1).
/// </summary>
[TestClass]
public sealed class SqlTypeNameParserTests
{
    [TestMethod]
    public void ParseTypeName_NotAtAName_IsEmptyAndTakesNothing()
    {
        SqlExpressionParser parser = ParserOver("NOT NULL");

        string typeName = parser.ParseTypeName(new HashSet<string>());

        Assert.AreEqual(string.Empty, typeName);
        Assert.IsTrue(parser.Cursor.IsKeyword("NOT"));
    }

    [TestMethod]
    public void ParseTypeName_NamesThenAConstraint_StopsAtTheConstraint()
    {
        SqlExpressionParser parser = ParserOver("double precision PRIMARY KEY");

        string typeName = parser.ParseTypeName(new HashSet<string>());

        Assert.AreEqual("double precision", typeName);
        Assert.IsTrue(parser.Cursor.IsKeyword("PRIMARY"));
    }

    [TestMethod]
    public void ParseTypeName_HexadecimalSize_IsAccepted()
    {
        SqlExpressionParser parser = ParserOver("blob(0x10)");

        string typeName = parser.ParseTypeName(new HashSet<string>());

        Assert.AreEqual("blob(0x10)", typeName);
    }

    [TestMethod]
    public void ParseTypeName_NoEndingKeywords_Throws()
    {
        SqlExpressionParser parser = ParserOver("int");

        Assert.ThrowsExactly<ArgumentNullException>(() => parser.ParseTypeName(null!));
    }

    [TestMethod]
    public void Parse_CollateWithAString_TakesTheStringAsTheName()
    {
        SqlExpression tree = Parse("a COLLATE 'nocase'");

        Assert.AreEqual(new SqlCollateExpression(Column("a"), "nocase"), tree);
    }

    [TestMethod]
    [DataRow("a COLLATE 1", "near \"1\": syntax error")]
    [DataRow("a COLLATE", "incomplete input")]
    public void Parse_CollateWithoutAName_IsSQLitesSyntaxError(string sql, string message)
    {
        string error = ErrorOf(sql);

        Assert.AreEqual(message, error);
    }
}

using Snip.Csvkit.Sql.Parsing.Statements;

namespace Snip.Csvkit.Sql.UnitTests.Parsing.Statements;

/// <summary>
/// The declared type SQLite keeps for a column. No page of the SQLite 3.50.4 documentation states it; every row is
/// observed from the pinned sqlite3 3.50.4 shell as <c>PRAGMA table_xinfo</c>'s type of a column declared with the type
/// name on the left (a standard type such as int shows there in upper case, which is not this method's concern).
/// </summary>
[TestClass]
public sealed class SqlDeclaredTypeTests
{
    [TestMethod]
    [DataRow("", "")]
    [DataRow("int", "int")]
    [DataRow("int  (  10 , 2 )", "int  (  10 , 2 )")]
    [DataRow("int generated", "int generated")]
    [DataRow("int generated foo", "int generated foo")]
    [DataRow("int always", "int always")]
    [DataRow("int generated always", "int")]
    [DataRow("int GENERATED   always", "int")]
    [DataRow("generated always", "")]
    [DataRow("xgenerated always", "x")]
    [DataRow("int /* d */ generated always", "int /* d */")]
    [DataRow("int generated always(1)", "int generated always(1)")]
    public void Of_GeneratedAlwaysAtTheEnd_IsRemoved(string typeName, string declared)
    {
        string type = SqlDeclaredType.Of(typeName);

        Assert.AreEqual(declared, type);
    }

    [TestMethod]
    [DataRow("\"b\"", "b")]
    [DataRow("[my] two", "my] tw")]
    [DataRow("'my type' \"two\"", "my type")]
    [DataRow("\"my\" 'type' two", "my")]
    [DataRow("my 'type' two", "my 'type' two")]
    [DataRow("'generated' always", "generated")]
    [DataRow("\"x\" 'text'", "x")]
    [DataRow("'a''b' c", "a'b")]
    [DataRow("'a''b'", "a'b")]
    [DataRow("\"a\"\"b\"", "a\"b")]
    [DataRow("[a] [b]", "a")]
    [DataRow("`a` `b`", "a")]
    public void Of_Quoted_IsDequotedAsSqliteDoes(string typeName, string declared)
    {
        string type = SqlDeclaredType.Of(typeName);

        Assert.AreEqual(declared, type);
    }

    /// <summary>Not observed: the lexer refuses an unclosed quote, so no parsed type name is one; step 2 still drops its last character, and step 3 reads to the end.</summary>
    [TestMethod]
    [DataRow("'open", "ope")]
    [DataRow("'a''b", "a'b")]
    [DataRow("'", "")]
    public void Of_UnclosedQuote_FollowsTheSameSteps(string typeName, string declared)
    {
        string type = SqlDeclaredType.Of(typeName);

        Assert.AreEqual(declared, type);
    }

    [TestMethod]
    public void Of_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => SqlDeclaredType.Of(null!));
    }
}

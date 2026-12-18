using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Lexing;
using Snip.Csvkit.Sql.Parsing.Expressions;

namespace Snip.Csvkit.Sql.UnitTests.Parsing.Expressions;

/// <summary>
/// The parsers' token cursor. SQLite's syntax error text is observed from the pinned sqlite3 3.50.4 shell (no page
/// words it): <c>near "&lt;token&gt;": syntax error</c>, or <c>incomplete input</c> when the text ends early.
/// </summary>
[TestClass]
public sealed class SqlTokenCursorTests
{
    [TestMethod]
    public void Current_CommentsBeforeAToken_AreSkipped()
    {
        SqlTokenCursor cursor = new("/* a */ -- b\n x");

        Assert.AreEqual(new SqlToken(SqlTokenKind.Identifier, "x", "x", 14), cursor.Current);
    }

    [TestMethod]
    public void Peek_Ahead_DoesNotMoveTheCursor()
    {
        SqlTokenCursor cursor = new("a + b");

        SqlToken ahead = cursor.Peek(2);

        Assert.AreEqual("b", ahead.Text);
        Assert.AreEqual("a", cursor.Current.Text);
    }

    [TestMethod]
    public void Peek_Negative_Throws()
    {
        SqlTokenCursor cursor = new("a");

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => cursor.Peek(-1));
    }

    [TestMethod]
    public void Advance_Always_RecordsWhereTheTakenTokenEnds()
    {
        SqlTokenCursor cursor = new("  abc  +");
        int before = cursor.PreviousEnd;

        SqlToken taken = cursor.Advance();

        Assert.AreEqual(0, before);
        Assert.AreEqual("abc", taken.Text);
        Assert.AreEqual(5, cursor.PreviousEnd);
        Assert.AreEqual("abc", cursor.Slice(2, cursor.PreviousEnd));
    }

    [TestMethod]
    public void Advance_PastTheEnd_KeepsGivingTheEnd()
    {
        SqlTokenCursor cursor = new("a");
        cursor.Advance();
        cursor.Advance();

        Assert.AreEqual(SqlTokenKind.EndOfInput, cursor.Current.Kind);
    }

    /// <summary>A token after the current one is not lexed until looked at, so an error before it is reported first.</summary>
    [TestMethod]
    public void Current_AnUnrecognizedTokenFurtherOn_IsNotLexedYet()
    {
        SqlTokenCursor cursor = new(") @");

        SqlException error = cursor.SyntaxError();

        Assert.AreEqual("near \")\": syntax error", error.Message);
        Assert.ThrowsExactly<SqlException>(() => cursor.Peek(1));
    }

    [TestMethod]
    public void TryTakeKeyword_MatchingKeyword_TakesIt()
    {
        SqlTokenCursor cursor = new("select x");

        bool taken = cursor.TryTakeKeyword("SELECT");

        Assert.IsTrue(taken);
        Assert.AreEqual("x", cursor.Current.Text);
    }

    [TestMethod]
    public void TryTakeKeyword_IdentifierSpelledLikeIt_LeavesIt()
    {
        SqlTokenCursor cursor = new("\"SELECT\"");

        bool taken = cursor.TryTakeKeyword("SELECT");

        Assert.IsFalse(taken);
    }

    [TestMethod]
    [DataRow("(", "(", true)]
    [DataRow("*", "*", true)]
    [DataRow("'('", "(", false)]
    [DataRow("((", "(", true)]
    public void IsSymbol_Token_MatchesOnlyOperatorsAndPunctuation(string sql, string symbol, bool expected)
    {
        SqlTokenCursor cursor = new(sql);

        bool isSymbol = cursor.IsSymbol(symbol);

        Assert.AreEqual(expected, isSymbol);
    }

    [TestMethod]
    public void ExpectKeyword_SomethingElse_IsASyntaxErrorAtIt()
    {
        SqlTokenCursor cursor = new("x");

        SqlException error = Assert.ThrowsExactly<SqlException>(() => cursor.ExpectKeyword("AS"));

        Assert.AreEqual("near \"x\": syntax error", error.Message);
    }

    [TestMethod]
    public void ExpectSymbol_TheEnd_IsIncompleteInput()
    {
        SqlTokenCursor cursor = new(string.Empty);

        SqlException error = Assert.ThrowsExactly<SqlException>(() => cursor.ExpectSymbol(")"));

        Assert.AreEqual("incomplete input", error.Message);
    }

    [TestMethod]
    public void ExpectSymbol_ThatSymbol_TakesIt()
    {
        SqlTokenCursor cursor = new(") x");

        cursor.ExpectSymbol(")");

        Assert.AreEqual("x", cursor.Current.Text);
    }

    [TestMethod]
    [DataRow("[a b]", "a b")]
    [DataRow("Key", "Key")]
    public void TakeName_Name_GivesItUnquotedInItsWrittenCase(string sql, string expected)
    {
        SqlTokenCursor cursor = new(sql);

        string name = cursor.TakeName();

        Assert.AreEqual(expected, name);
    }

    [TestMethod]
    public void TakeName_KeywordThatCannotBeAName_IsASyntaxError()
    {
        SqlTokenCursor cursor = new("FROM");

        SqlException error = Assert.ThrowsExactly<SqlException>(() => cursor.TakeName());

        Assert.AreEqual("near \"FROM\": syntax error", error.Message);
    }

    [TestMethod]
    public void Constructor_NoText_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new SqlTokenCursor(null!));
    }

    [TestMethod]
    public void NameOf_NoToken_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => SqlTokenCursor.NameOf(null!));
    }

    [TestMethod]
    public void IsSymbol_NoToken_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => SqlTokenCursor.IsSymbol(null!, "("));
    }
}

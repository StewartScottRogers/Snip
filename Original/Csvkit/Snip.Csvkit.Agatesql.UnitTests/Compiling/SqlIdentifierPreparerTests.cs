using Snip.Csvkit.Agatesql.Schema;

namespace Snip.Csvkit.Agatesql.Compiling;

/// <summary>Pins SQLAlchemy 2.1.10's <c>IdentifierPreparer</c> (<c>sql/compiler.py</c> lines 8137-8592) with the generic reserved words.</summary>
[TestClass]
public sealed class SqlIdentifierPreparerTests
{
    private readonly SqlIdentifierPreparer preparer = new(GenericReservedWords.Words);

    /// <summary>
    /// <c>_requires_quotes</c> (lines 8322-8336): a lower-case name of <c>[a-z0-9_$]</c> not starting with a digit or
    /// <c>$</c> and not reserved is written as it is; anything else is quoted, with <c>"</c> doubled.
    /// </summary>
    [TestMethod]
    [DataRow("text", "text")]
    [DataRow("a_b$1", "a_b$1")]
    [DataRow("", "\"\"")]
    [DataRow("select", "\"select\"")]
    [DataRow("SELECT", "\"SELECT\"")]
    [DataRow("Name", "\"Name\"")]
    [DataRow("1st", "\"1st\"")]
    [DataRow("$x", "\"$x\"")]
    [DataRow("my col", "\"my col\"")]
    [DataRow("a\"b", "\"a\"\"b\"")]
    [DataRow("a%b", "\"a%b\"")]
    [DataRow("caf\u00e9", "\"caf\u00e9\"")]
    public void Quote_Name_QuotesWhenSqlAlchemyDoes(string name, string expected)
    {
        Assert.AreEqual(expected, preparer.Quote(name));
    }

    /// <summary>
    /// <c>LEGAL_CHARACTERS</c> is <c>^[A-Z0-9_$]+$</c> with <c>re.I</c> (line 256): Python's Unicode case folding lets
    /// U+0131 and U+017F through, and <c>$</c> matches before a final newline, so such names stay unquoted.
    /// </summary>
    [TestMethod]
    [DataRow("\u0131d")]
    [DataRow("\u017Fx")]
    [DataRow("abc\n")]
    public void Quote_NamesPythonsRegexAccepts_StayUnquoted(string name)
    {
        Assert.AreEqual(name, preparer.Quote(name));
    }

    /// <summary>A newline that is not last, or a name that is only a newline, is quoted.</summary>
    [TestMethod]
    [DataRow("\n", "\"\n\"")]
    [DataRow("a\nb", "\"a\nb\"")]
    public void Quote_OtherNewlines_AreQuoted(string name, string expected)
    {
        Assert.AreEqual(expected, preparer.Quote(name));
    }

    /// <summary>Another dialect's quotes and percent doubling (<c>_escape_identifier</c>, lines 8268-8278).</summary>
    [TestMethod]
    public void Quote_OtherQuotesAndPercents_EscapeAsTheDialectSays()
    {
        SqlIdentifierPreparer backticks = new(GenericReservedWords.Words, "`", doublePercents: true);
        SqlIdentifierPreparer brackets = new(GenericReservedWords.Words, "[", "]");

        Assert.AreEqual("`a``b%%c`", backticks.Quote("a`b%c"));
        Assert.AreEqual("[a]]b]", brackets.Quote("a]b"));
        Assert.AreEqual("`", backticks.InitialQuote);
        Assert.AreEqual("`", backticks.FinalQuote);
        Assert.AreEqual("]", brackets.FinalQuote);
    }

    /// <summary><c>_check_reserved_token</c> (lines 279-295): a placeholder token in a name raises <c>CompileError</c>.</summary>
    [TestMethod]
    public void QuoteIdentifier_PlaceholderToken_ThrowsCompileError()
    {
        SqlCompileException error = Assert.ThrowsExactly<SqlCompileException>(() => preparer.Quote("x__[BIND_y"));

        Assert.AreEqual("Identifier 'x__[BIND_y' contains '__[BIND_', which is reserved for SQLAlchemy placeholder tokens", error.Message);
    }

    /// <summary>A name with <c>__[</c> but no token after it is quoted as usual: no capitals, lower case, no closing <c>_</c>, or the end.</summary>
    [TestMethod]
    [DataRow("__[bind_")]
    [DataRow("__[_")]
    [DataRow("__[AB")]
    [DataRow("__[AB-")]
    [DataRow("__[")]
    public void QuoteIdentifier_BracketWithoutToken_Quotes(string name)
    {
        Assert.AreEqual("\"" + name + "\"", preparer.Quote(name));
    }

    /// <summary>The search goes on past a <c>__[</c> with no token to a later one.</summary>
    [TestMethod]
    public void QuoteIdentifier_LaterToken_IsFound()
    {
        SqlCompileException error = Assert.ThrowsExactly<SqlCompileException>(() => preparer.Quote("__[x __[POSTCOMPILE_p"));

        Assert.AreEqual("Identifier '__[x __[POSTCOMPILE_p' contains '__[POSTCOMPILE_', which is reserved for SQLAlchemy placeholder tokens", error.Message);
    }

    /// <summary><c>format_table</c> (lines 8508-8526) and <c>format_column</c> (lines 8547-8577).</summary>
    [TestMethod]
    public void FormatTableAndColumn_Names_QuoteEachPart()
    {
        SqlColumn column = new("Col", new SqlTextType(), Nullable: true);

        Assert.AreEqual("\"Order\".items", preparer.FormatTable(new SqlTable("items", "Order", [], [])));
        Assert.AreEqual("items", preparer.FormatTable(new SqlTable("items", null, [], [])));
        Assert.AreEqual("\"Col\"", preparer.FormatColumn(column));
        Assert.AreSame(GenericReservedWords.Words, preparer.ReservedWords);
    }

    /// <summary>Null arguments are refused.</summary>
    [TestMethod]
    public void Methods_NullArguments_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => preparer.FormatTable(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => preparer.FormatColumn(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => preparer.RequiresQuotes(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => preparer.QuoteIdentifier(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => new NullEscapingPreparer().EscapeNull());
    }

    private sealed class NullEscapingPreparer() : SqlIdentifierPreparer(GenericReservedWords.Words)
    {
        public string EscapeNull() => EscapeIdentifier(null!);
    }
}

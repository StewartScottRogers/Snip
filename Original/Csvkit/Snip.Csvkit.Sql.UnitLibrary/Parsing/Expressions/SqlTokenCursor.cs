using Snip.Csvkit.Sql.Lexing;

namespace Snip.Csvkit.Sql.Parsing.Expressions;

/// <summary>
/// The parsers' view of a statement's tokens: the current token, lookahead, and SQLite's syntax error at a token.
/// Comments are skipped. Tokens are lexed only when first looked at, as SQLite's parser asks its tokenizer for one
/// token at a time, so a syntax error is reported before an unrecognized token further on.
/// </summary>
public sealed class SqlTokenCursor
{
    private readonly string sql;

    private readonly SqlLexer lexer;

    private readonly List<SqlToken> lookahead = [];

    /// <summary>Creates a cursor at the start of <paramref name="sql"/>.</summary>
    /// <param name="sql">The SQL text.</param>
    public SqlTokenCursor(string sql)
    {
        ArgumentNullException.ThrowIfNull(sql);
        this.sql = sql;
        lexer = new SqlLexer(sql);
    }

    /// <summary>The token at the cursor; <see cref="SqlTokenKind.EndOfInput"/> once the text is used up.</summary>
    /// <exception cref="SqlException">It is a token SQLite does not recognize.</exception>
    public SqlToken Current => Peek(0);

    /// <summary>The index just past the last token taken, or 0 before any is taken.</summary>
    public int PreviousEnd { get; private set; }

    /// <summary>How deeply the text read so far nests, shared by every parser on this cursor.</summary>
    internal SqlNestingLimits Nesting { get; } = new();

    /// <summary>Whether the text being read is a trigger's WHEN clause or body, where RAISE may stand and some clauses may not.</summary>
    internal bool IsInTrigger { get; set; }

    /// <summary>The token <paramref name="ahead"/> places after the current one (0 is the current token).</summary>
    /// <param name="ahead">How many tokens ahead to look.</param>
    /// <returns>The token.</returns>
    /// <exception cref="SqlException">That token, or one before it, is one SQLite does not recognize.</exception>
    public SqlToken Peek(int ahead)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(ahead);
        while (lookahead.Count <= ahead)
        {
            lookahead.Add(NextSignificant());
        }

        return lookahead[ahead];
    }

    /// <summary>Takes the current token and moves past it.</summary>
    /// <returns>The token taken.</returns>
    public SqlToken Advance()
    {
        SqlToken token = Current;
        lookahead.RemoveAt(0);
        PreviousEnd = token.Offset + token.Text.Length;
        return token;
    }

    /// <summary>True when the current token is the keyword <paramref name="keyword"/>.</summary>
    /// <param name="keyword">The keyword, in upper case.</param>
    /// <returns>Whether it is.</returns>
    public bool IsKeyword(string keyword) => Current.Kind == SqlTokenKind.Keyword && Current.Value == keyword;

    /// <summary>True when the current token is the operator or punctuation <paramref name="symbol"/>, such as <c>(</c> or <c>*</c>.</summary>
    /// <param name="symbol">The symbol.</param>
    /// <returns>Whether it is.</returns>
    public bool IsSymbol(string symbol) => IsSymbol(Current, symbol);

    /// <summary>True when the current token can stand as a name: an identifier, or a keyword SQLite accepts as one (<see cref="SqlNameKeywords"/>).</summary>
    public bool IsName => SqlNameKeywords.IsName(Current);

    /// <summary>Takes the current token when it is the keyword <paramref name="keyword"/>.</summary>
    /// <param name="keyword">The keyword, in upper case.</param>
    /// <returns>Whether it was taken.</returns>
    public bool TryTakeKeyword(string keyword) => IsKeyword(keyword) && Take();

    /// <summary>Takes the current token when it is the symbol <paramref name="symbol"/>.</summary>
    /// <param name="symbol">The symbol.</param>
    /// <returns>Whether it was taken.</returns>
    public bool TryTakeSymbol(string symbol) => IsSymbol(symbol) && Take();

    /// <summary>Takes the keyword <paramref name="keyword"/>, which must be the current token.</summary>
    /// <param name="keyword">The keyword, in upper case.</param>
    /// <exception cref="SqlException">The current token is something else: SQLite's syntax error at it.</exception>
    public void ExpectKeyword(string keyword)
    {
        if (!TryTakeKeyword(keyword))
        {
            throw SyntaxError();
        }
    }

    /// <summary>Takes the symbol <paramref name="symbol"/>, which must be the current token.</summary>
    /// <param name="symbol">The symbol.</param>
    /// <exception cref="SqlException">The current token is something else: SQLite's syntax error at it.</exception>
    public void ExpectSymbol(string symbol)
    {
        if (!TryTakeSymbol(symbol))
        {
            throw SyntaxError();
        }
    }

    /// <summary>Takes a name (<see cref="IsName"/>), which must be the current token.</summary>
    /// <returns>The name: an identifier without its quotes, or a keyword in the case it was written.</returns>
    /// <exception cref="SqlException">The current token is not a name: SQLite's syntax error at it.</exception>
    public string TakeName()
    {
        if (!IsName)
        {
            throw SyntaxError();
        }

        return NameOf(Advance());
    }

    /// <summary>
    /// SQLite's syntax error at the current token: <c>near "&lt;token&gt;": syntax error</c> with the token as written,
    /// or <c>incomplete input</c> at the end of the text (observed from the pinned sqlite3 3.50.4 shell; no page words it).
    /// </summary>
    /// <returns>The exception, for the caller to throw.</returns>
    public SqlException SyntaxError()
    {
        SqlToken token = Current;
        return token.Kind == SqlTokenKind.EndOfInput
            ? new SqlException("incomplete input")
            : new SqlException($"near \"{token.Text}\": syntax error");
    }

    /// <summary>The SQL text from <paramref name="start"/> up to <paramref name="end"/>, such as a result column's text.</summary>
    /// <param name="start">The index of the first character.</param>
    /// <param name="end">The index just past the last character.</param>
    /// <returns>The text.</returns>
    public string Slice(int start, int end) => sql[start..end];

    /// <summary>
    /// The name a token stands for: a keyword used as a name keeps the case it was written in (<c>key</c>), anything
    /// else is its value (an identifier without its quotes).
    /// </summary>
    /// <param name="token">The token.</param>
    /// <returns>The name.</returns>
    public static string NameOf(SqlToken token)
    {
        ArgumentNullException.ThrowIfNull(token);
        return token.Kind == SqlTokenKind.Keyword ? token.Text : token.Value;
    }

    /// <summary>True when <paramref name="token"/> is the operator or punctuation <paramref name="symbol"/>.</summary>
    /// <param name="token">The token.</param>
    /// <param name="symbol">The symbol.</param>
    /// <returns>Whether it is.</returns>
    public static bool IsSymbol(SqlToken token, string symbol)
    {
        ArgumentNullException.ThrowIfNull(token);
        return token.Kind is SqlTokenKind.Operator or SqlTokenKind.Punctuation && token.Text == symbol;
    }

    private bool Take()
    {
        Advance();
        return true;
    }

    private SqlToken NextSignificant()
    {
        SqlToken token;
        do
        {
            token = lexer.Next();
        }
        while (token.Kind == SqlTokenKind.Comment);

        return token;
    }
}

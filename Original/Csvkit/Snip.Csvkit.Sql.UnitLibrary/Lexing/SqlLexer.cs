namespace Snip.Csvkit.Sql.Lexing;

/// <summary>
/// Splits SQLite SQL text into tokens one at a time, as SQLite's tokenizer feeds its parser, so a parser that stops at
/// a syntax error never sees a later unrecognized token. White space is skipped; comments are yielded as tokens.
/// </summary>
public sealed class SqlLexer
{
    private readonly string sql;

    private int position;

    /// <summary>Creates a lexer over <paramref name="sql"/>, positioned at its start.</summary>
    /// <param name="sql">The SQL text.</param>
    public SqlLexer(string sql)
    {
        ArgumentNullException.ThrowIfNull(sql);
        this.sql = sql;
    }

    /// <summary>Lexes the whole of <paramref name="sql"/>.</summary>
    /// <param name="sql">The SQL text.</param>
    /// <returns>Every token in order, the last one <see cref="SqlTokenKind.EndOfInput"/>.</returns>
    /// <exception cref="SqlException">The text holds a token SQLite does not recognize.</exception>
    public static IReadOnlyList<SqlToken> Tokenize(string sql)
    {
        SqlLexer lexer = new(sql);
        List<SqlToken> tokens = [];
        SqlToken token;
        do
        {
            token = lexer.Next();
            tokens.Add(token);
        }
        while (token.Kind != SqlTokenKind.EndOfInput);

        return tokens;
    }

    /// <summary>Yields the next token, or <see cref="SqlTokenKind.EndOfInput"/> once the text is used up.</summary>
    /// <returns>The token.</returns>
    /// <exception cref="SqlException">
    /// The next token is one SQLite does not recognize; the message is SQLite's, <c>unrecognized token: "&lt;text&gt;"</c>.
    /// </exception>
    public SqlToken Next()
    {
        position = SqlCharacters.SkipWhile(sql, position, SqlCharacters.IsSpace);
        if (position == sql.Length)
        {
            return new SqlToken(SqlTokenKind.EndOfInput, string.Empty, string.Empty, position);
        }

        SqlScan scan = SqlTokenScanner.Scan(sql, position);
        string text = sql[position..scan.End];
        if (scan.IsUnrecognized)
        {
            throw new SqlException($"unrecognized token: \"{text}\"");
        }

        SqlToken token = new(scan.Kind, text, scan.Value, position);
        position = scan.End;
        return token;
    }
}

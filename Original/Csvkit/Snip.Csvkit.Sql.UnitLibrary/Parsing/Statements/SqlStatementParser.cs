using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Lexing;
using Snip.Csvkit.Sql.Parsing.Expressions;

namespace Snip.Csvkit.Sql.Parsing.Statements;

/// <summary>
/// Parses SQLite statements into the syntax tree: SELECT (through <see cref="ISqlSelectClauseParser"/>), CREATE TABLE,
/// CREATE INDEX, CREATE VIEW, INSERT, REPLACE, UPDATE, DELETE, DROP, BEGIN, COMMIT, END, ROLLBACK, SAVEPOINT and RELEASE
/// (sqlite.org <c>lang.html</c> and the pages each statement's parser cites). A statement outside that subset
/// (<c>CREATE TRIGGER</c>, <c>PRAGMA</c>, <c>ALTER TABLE</c>, ...) is SQLite's syntax error at the first keyword the subset
/// does not take, so it fails loudly instead of being skipped.
/// </summary>
public sealed class SqlStatementParser
{
    private static readonly Dictionary<string, Func<SqlStatementParser, SqlStatement>> StatementsByKeyword = new(StringComparer.Ordinal)
    {
        ["SELECT"] = parser => parser.Clauses.ParseSelect(parser.Cursor),
        ["VALUES"] = parser => parser.Clauses.ParseSelect(parser.Cursor),
        ["WITH"] = parser => parser.ParseWithStatement(),
        ["CREATE"] = SqlCreateParser.Parse,
        ["INSERT"] = parser => SqlInsertParser.Parse(parser, []),
        ["REPLACE"] = parser => SqlInsertParser.Parse(parser, []),
        ["UPDATE"] = parser => SqlUpdateParser.Parse(parser, []),
        ["DELETE"] = parser => SqlDeleteParser.Parse(parser, []),
        ["DROP"] = SqlDropParser.Parse,
        ["BEGIN"] = SqlTransactionParser.ParseBegin,
        ["COMMIT"] = SqlTransactionParser.ParseCommit,
        ["END"] = SqlTransactionParser.ParseCommit,
        ["ROLLBACK"] = SqlTransactionParser.ParseRollback,
        ["SAVEPOINT"] = SqlTransactionParser.ParseSavepoint,
        ["RELEASE"] = SqlTransactionParser.ParseRelease,
    };

    private static readonly Dictionary<string, Func<SqlStatementParser, SqlList<SqlCommonTableExpression>, SqlStatement>> StatementsAfterWith = new(StringComparer.Ordinal)
    {
        ["SELECT"] = (parser, with) => parser.Clauses.ParseSelect(parser.Cursor) with { With = with },
        ["VALUES"] = (parser, with) => parser.Clauses.ParseSelect(parser.Cursor) with { With = with },
        ["INSERT"] = SqlInsertParser.Parse,
        ["REPLACE"] = SqlInsertParser.Parse,
        ["UPDATE"] = SqlUpdateParser.Parse,
        ["DELETE"] = SqlDeleteParser.Parse,
    };

    /// <summary>Creates a parser reading from <paramref name="cursor"/>.</summary>
    /// <param name="cursor">The cursor.</param>
    /// <param name="clauses">Parses each SELECT, WITH clause and UPDATE's FROM clause.</param>
    public SqlStatementParser(SqlTokenCursor cursor, ISqlSelectClauseParser clauses)
    {
        ArgumentNullException.ThrowIfNull(cursor);
        ArgumentNullException.ThrowIfNull(clauses);
        Cursor = cursor;
        Clauses = clauses;
        Expressions = new SqlExpressionParser(cursor, clauses);
    }

    /// <summary>The cursor the parser reads from.</summary>
    public SqlTokenCursor Cursor { get; }

    /// <summary>The parser of each SELECT, WITH clause and FROM clause.</summary>
    public ISqlSelectClauseParser Clauses { get; }

    /// <summary>The parser of each expression, sharing the cursor.</summary>
    public SqlExpressionParser Expressions { get; }

    /// <summary>
    /// Parses every statement of <paramref name="sql"/>, separated by semicolons; empty statements (<c>;;</c>) are
    /// skipped, as the sqlite3 shell skips them (observed).
    /// </summary>
    /// <param name="sql">The SQL text.</param>
    /// <param name="clauses">Parses each SELECT, WITH clause and UPDATE's FROM clause.</param>
    /// <returns>The statements, in order; empty for text holding none.</returns>
    /// <exception cref="SqlException">A statement is malformed: SQLite's error at the first token that does not fit.</exception>
    public static SqlList<SqlStatement> Parse(string sql, ISqlSelectClauseParser clauses)
    {
        return SqlDeepStack.Run(() => ParseAll(new SqlStatementParser(new SqlTokenCursor(sql), clauses)));
    }

    /// <summary>Parses one statement at the cursor and leaves the cursor on the token after it, such as its <c>;</c>.</summary>
    /// <returns>The statement's tree.</returns>
    /// <exception cref="SqlException">The statement is malformed or outside the subset: SQLite's error text.</exception>
    public SqlStatement ParseStatement() => Dispatch(StatementsByKeyword)(this);

    private bool IsAtEnd => Cursor.Current.Kind == SqlTokenKind.EndOfInput;

    private static SqlList<SqlStatement> ParseAll(SqlStatementParser parser)
    {
        List<SqlStatement> statements = [];
        while (parser.SkipSemicolons())
        {
            statements.Add(parser.ParseStatement());
            if (!parser.IsAtEnd)
            {
                parser.Cursor.ExpectSymbol(";");
            }
        }

        return new SqlList<SqlStatement>(statements);
    }

    private bool SkipSemicolons()
    {
        while (Cursor.TryTakeSymbol(";"))
        {
        }

        return !IsAtEnd;
    }

    /// <summary>
    /// <c>WITH ...</c> then a SELECT, INSERT, REPLACE, UPDATE or DELETE (sqlite.org <c>lang_with.html</c>); anything
    /// else after the clause is a syntax error at it (observed: <c>WITH x AS (SELECT 1) CREATE ...</c> is
    /// <c>near "create": syntax error</c>).
    /// </summary>
    private SqlStatement ParseWithStatement()
    {
        SqlList<SqlCommonTableExpression> with = Clauses.ParseWith(Cursor);
        return Dispatch(StatementsAfterWith)(this, with);
    }

    private TParse Dispatch<TParse>(Dictionary<string, TParse> parsers)
    {
        SqlToken token = Cursor.Current;
        if (token.Kind == SqlTokenKind.Keyword && parsers.TryGetValue(token.Value, out TParse? parse))
        {
            return parse;
        }

        throw Cursor.SyntaxError();
    }
}

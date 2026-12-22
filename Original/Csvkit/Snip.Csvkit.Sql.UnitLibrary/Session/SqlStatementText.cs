using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Lexing;
using Snip.Csvkit.Sql.Parsing.Expressions;
using Snip.Csvkit.Sql.Parsing.Select;
using Snip.Csvkit.Sql.Parsing.Statements;

namespace Snip.Csvkit.Sql.Session;

/// <summary>
/// The one statement a text holds, read as CPython's <c>sqlite3</c> reads it (<c>pysqlite_statement_create</c>,
/// <c>Modules/_sqlite/statement.c</c>, v3.14.0).
/// </summary>
/// <param name="Statement">The statement, or null when the text holds only white space, comments and semicolons.</param>
/// <param name="BeginsTransaction">
/// Whether CPython opens a transaction before running it: the text's first word is INSERT, UPDATE, DELETE or REPLACE. A
/// <c>WITH ... INSERT</c> does not.
/// </param>
internal sealed record SqlStatementText(SqlStatement? Statement, bool BeginsTransaction)
{
    private static readonly HashSet<string> WordsThatBeginATransaction = new(StringComparer.Ordinal) { "INSERT", "UPDATE", "DELETE", "REPLACE" };

    /// <summary>Parses the text's statement, which may end with one semicolon.</summary>
    /// <exception cref="SqlException">
    /// The statement is malformed; or something other than white space and comments follows its semicolon, which CPython
    /// checks once the first statement has compiled: <c>You can only execute one statement at a time.</c>
    /// </exception>
    internal static SqlStatementText Parse(string sql)
    {
        SqlTokenCursor cursor = new(sql);
        bool beginsTransaction = cursor.Current.Kind == SqlTokenKind.Keyword && WordsThatBeginATransaction.Contains(cursor.Current.Value);
        while (cursor.TryTakeSymbol(";"))
        {
        }

        if (IsAtEnd(cursor))
        {
            return new SqlStatementText(null, false);
        }

        SqlStatement statement = new SqlStatementParser(cursor, new SqlSelectParser()).ParseStatement();
        if (!IsAtEnd(cursor))
        {
            cursor.ExpectSymbol(";");
            RequireNothingMore(cursor);
        }

        return new SqlStatementText(statement, beginsTransaction);
    }

    private static bool IsAtEnd(SqlTokenCursor cursor) => cursor.Current.Kind == SqlTokenKind.EndOfInput;

    private static void RequireNothingMore(SqlTokenCursor cursor)
    {
        bool isAtEnd;
        try
        {
            isAtEnd = IsAtEnd(cursor);
        }
        catch (SqlException)
        {
            // CPython looks at the rest without compiling it, so an unrecognized token there is only "more text".
            isAtEnd = false;
        }

        if (!isAtEnd)
        {
            throw new SqlException("You can only execute one statement at a time.", PythonSqliteErrorClass.ProgrammingError);
        }
    }
}

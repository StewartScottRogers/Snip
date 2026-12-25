using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Lexing;
using Snip.Csvkit.Sql.Parsing.Expressions;

namespace Snip.Csvkit.Sql.Parsing.Statements;

/// <summary>
/// <c>CREATE [TEMP] TRIGGER [IF NOT EXISTS] [schema.]name [BEFORE|AFTER|INSTEAD OF] DELETE|INSERT|UPDATE [OF column, ...]
/// ON [schema.]table [FOR EACH ROW] [WHEN expr] BEGIN statement; ... END</c> (sqlite.org <c>lang_createtrigger.html</c>). While
/// <see cref="SqlTokenCursor.IsInTrigger"/> is set, the other parsers take RAISE and refuse what a trigger may not hold.
/// </summary>
internal static class SqlCreateTriggerParser
{
    private static readonly Dictionary<string, Func<SqlStatementParser, SqlStatement>> BodyStatements = new(StringComparer.Ordinal)
    {
        ["SELECT"] = SqlStatementTerms.ParseSelect,
        ["VALUES"] = SqlStatementTerms.ParseSelect,
        ["WITH"] = SqlStatementTerms.ParseSelect,
        ["INSERT"] = parser => SqlInsertParser.Parse(parser, []),
        ["REPLACE"] = parser => SqlInsertParser.Parse(parser, []),
        ["UPDATE"] = parser => SqlUpdateParser.Parse(parser, []),
        ["DELETE"] = parser => SqlDeleteParser.Parse(parser, []),
    };

    /// <summary>Parses the rest of a CREATE TRIGGER, the cursor after <c>TRIGGER</c>.</summary>
    /// <param name="parser">The statement parser.</param>
    /// <param name="isTemporary">True after <c>TEMP</c> or <c>TEMPORARY</c>.</param>
    /// <returns>The statement.</returns>
    internal static SqlCreateTriggerStatement Parse(SqlStatementParser parser, bool isTemporary)
    {
        SqlTokenCursor cursor = parser.Cursor;
        bool ifNotExists = SqlCreateParser.TakeIfNotExists(parser);
        SqlQualifiedName trigger = SqlStatementTerms.TakeQualifiedName(cursor, out int nameOffset);
        SqlTriggerTime time = TakeTime(cursor);
        SqlTriggerEvent triggerEvent = TakeEvent(cursor);
        SqlList<string> updateOf = triggerEvent == SqlTriggerEvent.Update && cursor.TryTakeKeyword("OF") ? TakeColumns(cursor) : [];
        cursor.ExpectKeyword("ON");
        SqlQualifiedName on = SqlStatementTerms.TakeQualifiedName(cursor);
        TakeForEachRow(cursor);
        cursor.IsInTrigger = true;
        SqlExpression? when = cursor.TryTakeKeyword("WHEN") ? parser.Expressions.ParseExpression() : null;
        SqlList<SqlStatement> body = ParseBody(parser);
        cursor.IsInTrigger = false;
        string definition = cursor.Slice(nameOffset, cursor.PreviousEnd);
        SqlList<SqlQualifiedName> named = SqlSelectReferenceCollector.NamedIn(when, body, cursor.Nesting);
        return new SqlCreateTriggerStatement(isTemporary, ifNotExists, trigger, time, triggerEvent, updateOf, on, when, body, definition, named);
    }

    private static SqlTriggerTime TakeTime(SqlTokenCursor cursor)
    {
        if (cursor.TryTakeKeyword("INSTEAD"))
        {
            cursor.ExpectKeyword("OF");
            return SqlTriggerTime.InsteadOf;
        }

        if (cursor.TryTakeKeyword("AFTER"))
        {
            return SqlTriggerTime.After;
        }

        cursor.TryTakeKeyword("BEFORE");
        return SqlTriggerTime.Before;
    }

    private static SqlTriggerEvent TakeEvent(SqlTokenCursor cursor)
    {
        if (cursor.TryTakeKeyword("INSERT"))
        {
            return SqlTriggerEvent.Insert;
        }

        if (cursor.TryTakeKeyword("UPDATE"))
        {
            return SqlTriggerEvent.Update;
        }

        cursor.ExpectKeyword("DELETE");
        return SqlTriggerEvent.Delete;
    }

    private static SqlList<string> TakeColumns(SqlTokenCursor cursor)
    {
        List<string> columns = [SqlStatementTerms.TakeName(cursor)];
        while (cursor.TryTakeSymbol(","))
        {
            columns.Add(SqlStatementTerms.TakeName(cursor));
        }

        return new SqlList<string>(columns);
    }

    // FOR EACH STATEMENT is a syntax error at STATEMENT (observed).
    private static void TakeForEachRow(SqlTokenCursor cursor)
    {
        if (cursor.TryTakeKeyword("FOR"))
        {
            cursor.ExpectKeyword("EACH");
            cursor.ExpectKeyword("ROW");
        }
    }

    private static SqlList<SqlStatement> ParseBody(SqlStatementParser parser)
    {
        parser.Cursor.ExpectKeyword("BEGIN");
        List<SqlStatement> body = [];
        do
        {
            body.Add(ParseBodyStatement(parser));
            parser.Cursor.ExpectSymbol(";");
        }
        while (!parser.Cursor.TryTakeKeyword("END"));

        return new SqlList<SqlStatement>(body);
    }

    private static SqlStatement ParseBodyStatement(SqlStatementParser parser)
    {
        SqlToken token = parser.Cursor.Current;
        return token.Kind == SqlTokenKind.Keyword && BodyStatements.TryGetValue(token.Value, out Func<SqlStatementParser, SqlStatement>? parse)
            ? parse(parser)
            : throw parser.Cursor.SyntaxError();
    }
}

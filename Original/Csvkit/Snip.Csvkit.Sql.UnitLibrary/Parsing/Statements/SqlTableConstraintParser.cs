using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;

namespace Snip.Csvkit.Sql.Parsing.Statements;

/// <summary>
/// One table constraint (sqlite.org <c>syntax/table-constraint.html</c>): <c>PRIMARY KEY (indexed-column, ...)</c>,
/// <c>UNIQUE (indexed-column, ...)</c> and <c>CHECK (expr)</c>, each with an optional <c>ON CONFLICT</c>, and
/// <c>FOREIGN KEY (column, ...) foreign-key-clause [[NOT] DEFERRABLE ...]</c>. Observed beyond the page: a PRIMARY KEY's
/// list may end with <c>AUTOINCREMENT</c> before its <c>)</c>, which parses and is not kept; a CHECK's ON CONFLICT
/// parses and is not kept either, as SQLite always aborts on a failed CHECK.
/// </summary>
internal static class SqlTableConstraintParser
{
    /// <summary>Parses the table constraint at the cursor, which is on PRIMARY, UNIQUE, CHECK or FOREIGN.</summary>
    /// <param name="parser">The statement parser.</param>
    /// <param name="name">The name given by the last <c>CONSTRAINT name</c>, or null.</param>
    /// <returns>The constraint.</returns>
    internal static SqlTableConstraint Parse(SqlStatementParser parser, string? name) => parser.Cursor.Advance().Value switch
    {
        "PRIMARY" => ParsePrimaryKey(parser, name),
        "UNIQUE" => new SqlUniqueTableConstraint(name, SqlStatementTerms.ParseIndexedColumns(parser), SqlStatementTerms.TakeOnConflict(parser.Cursor)),
        "CHECK" => ParseCheck(parser, name),
        _ => ParseForeignKey(parser, name),
    };

    private static SqlPrimaryKeyTableConstraint ParsePrimaryKey(SqlStatementParser parser, string? name)
    {
        parser.Cursor.ExpectKeyword("KEY");
        parser.Cursor.ExpectSymbol("(");
        List<SqlIndexedColumn> columns = [SqlStatementTerms.ParseIndexedColumn(parser)];
        while (parser.Cursor.TryTakeSymbol(","))
        {
            columns.Add(SqlStatementTerms.ParseIndexedColumn(parser));
        }

        parser.Cursor.TryTakeKeyword("AUTOINCREMENT");
        parser.Cursor.ExpectSymbol(")");
        return new SqlPrimaryKeyTableConstraint(name, new SqlList<SqlIndexedColumn>(columns), SqlStatementTerms.TakeOnConflict(parser.Cursor));
    }

    private static SqlCheckTableConstraint ParseCheck(SqlStatementParser parser, string? name)
    {
        (SqlExpression condition, string text) = SqlStatementTerms.ParseCheckCondition(parser);
        SqlCheckTableConstraint check = new(name, condition, text);
        SqlStatementTerms.TakeOnConflict(parser.Cursor);
        return check;
    }

    private static SqlForeignKeyTableConstraint ParseForeignKey(SqlStatementParser parser, string? name)
    {
        parser.Cursor.ExpectKeyword("KEY");
        SqlList<string> columns = SqlForeignKeyClauseParser.TakeColumnNames(parser.Cursor);
        SqlForeignKeyReference references = SqlForeignKeyClauseParser.Parse(parser.Cursor);
        if (parser.Cursor.IsKeyword("NOT") || parser.Cursor.IsKeyword("DEFERRABLE"))
        {
            SqlForeignKeyClauseParser.SkipDeferrable(parser.Cursor);
        }

        return new SqlForeignKeyTableConstraint(name, columns, references);
    }
}

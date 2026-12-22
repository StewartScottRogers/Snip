using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Lexing;
using Snip.Csvkit.Sql.Parsing.Expressions;

namespace Snip.Csvkit.Sql.Parsing.Statements;

/// <summary>
/// <c>CREATE [TEMP] TABLE [IF NOT EXISTS] [schema.]name (column-def, ... [, table-constraint ...]) [table-options]</c>,
/// or <c>... name AS select</c> (sqlite.org <c>lang_createtable.html</c>). At least one column comes first; table
/// constraints follow the last column, and a comma between two table constraints may be left out (observed:
/// <c>PRIMARY KEY (a) UNIQUE (a)</c> parses). The options are <c>WITHOUT ROWID</c> and <c>STRICT</c>, separated by
/// commas; any other name there is <c>unknown table option: &lt;name as written&gt;</c> (observed).
/// </summary>
internal static class SqlCreateTableParser
{
    private static readonly HashSet<string> TableConstraintKeywords = new(StringComparer.Ordinal) { "CONSTRAINT", "PRIMARY", "UNIQUE", "CHECK", "FOREIGN" };

    /// <summary>Parses the rest of a CREATE TABLE, the cursor after <c>TABLE</c>.</summary>
    /// <param name="parser">The statement parser.</param>
    /// <param name="isTemporary">True after <c>TEMP</c> or <c>TEMPORARY</c>.</param>
    /// <returns>The statement.</returns>
    internal static SqlCreateTableStatement Parse(SqlStatementParser parser, bool isTemporary)
    {
        bool ifNotExists = SqlCreateParser.TakeIfNotExists(parser);
        SqlQualifiedName table = SqlStatementTerms.TakeQualifiedName(parser.Cursor, out int nameOffset);
        if (parser.Cursor.TryTakeKeyword("AS"))
        {
            SqlSelectStatement select = SqlStatementTerms.ParseSelect(parser);
            return new SqlCreateTableStatement(isTemporary, ifNotExists, table, [], [], select, false, false);
        }

        parser.Cursor.ExpectSymbol("(");
        SqlList<SqlColumnDefinition> columns = ParseColumns(parser);
        SqlList<SqlTableConstraint> constraints = ParseTableConstraints(parser);
        parser.Cursor.ExpectSymbol(")");
        int end = parser.Cursor.PreviousEnd;
        TableOptions options = ParseOptions(parser.Cursor);
        if (parser.Cursor.PreviousEnd > end)
        {
            end = parser.Cursor.Current.Offset;
        }

        return new SqlCreateTableStatement(isTemporary, ifNotExists, table, columns, constraints, null, options.IsWithoutRowId, options.IsStrict)
        {
            Definition = parser.Cursor.Slice(nameOffset, end),
        };
    }

    /// <summary>
    /// The column definitions: one, then more after each comma until a comma is followed by a table constraint, where
    /// the cursor is left on that constraint.
    /// </summary>
    private static SqlList<SqlColumnDefinition> ParseColumns(SqlStatementParser parser)
    {
        List<SqlColumnDefinition> columns = [SqlColumnDefinitionParser.Parse(parser)];
        while (parser.Cursor.IsSymbol(",") && !IsTableConstraintStart(parser.Cursor.Peek(1)))
        {
            parser.Cursor.Advance();
            columns.Add(SqlColumnDefinitionParser.Parse(parser));
        }

        return new SqlList<SqlColumnDefinition>(columns);
    }

    /// <summary>
    /// The table constraints after the columns. A <c>CONSTRAINT name</c> names every constraint after it up to the
    /// next comma, and may name none (observed: <c>CONSTRAINT c CHECK (a&lt;10) CHECK (a&lt;5)</c> reports both
    /// failures as <c>c</c>; <c>(a, CONSTRAINT c)</c> parses).
    /// </summary>
    private static SqlList<SqlTableConstraint> ParseTableConstraints(SqlStatementParser parser)
    {
        List<SqlTableConstraint> constraints = [];
        string? name = null;
        while (true)
        {
            if (parser.Cursor.TryTakeSymbol(","))
            {
                name = null;
                ExpectTableConstraintStart(parser.Cursor);
            }

            if (parser.Cursor.TryTakeKeyword("CONSTRAINT"))
            {
                name = SqlStatementTerms.TakeName(parser.Cursor);
            }
            else if (IsTableConstraintStart(parser.Cursor.Current))
            {
                constraints.Add(SqlTableConstraintParser.Parse(parser, name));
            }
            else
            {
                return new SqlList<SqlTableConstraint>(constraints);
            }
        }
    }

    private static void ExpectTableConstraintStart(SqlTokenCursor cursor)
    {
        if (!IsTableConstraintStart(cursor.Current))
        {
            throw cursor.SyntaxError();
        }
    }

    private static bool IsTableConstraintStart(SqlToken token) =>
        token.Kind == SqlTokenKind.Keyword && TableConstraintKeywords.Contains(token.Value);

    /// <summary>
    /// <c>WITHOUT ROWID</c> and <c>STRICT</c>, separated by commas, each compared as written ignoring ASCII case. The
    /// first may be left out before its comma (observed: <c>CREATE TABLE t(a) , STRICT</c> parses).
    /// </summary>
    private static TableOptions ParseOptions(SqlTokenCursor cursor)
    {
        TableOptions options = new(false, false);
        if (cursor.IsKeyword("WITHOUT") || SqlStatementTerms.IsNameOrString(cursor))
        {
            options = TakeOption(cursor, options);
        }

        while (cursor.TryTakeSymbol(","))
        {
            options = TakeOption(cursor, options);
        }

        return options;
    }

    private static TableOptions TakeOption(SqlTokenCursor cursor, TableOptions options) =>
        cursor.TryTakeKeyword("WITHOUT")
            ? options with { IsWithoutRowId = TakeOption(cursor, "ROWID") }
            : options with { IsStrict = TakeOption(cursor, "STRICT") };

    /// <summary>Takes the option's name, which must be <paramref name="expected"/> as written (a quoted name is not).</summary>
    private static bool TakeOption(SqlTokenCursor cursor, string expected)
    {
        if (!SqlStatementTerms.IsNameOrString(cursor))
        {
            throw cursor.SyntaxError();
        }

        string written = cursor.Advance().Text;
        if (!string.Equals(written, expected, StringComparison.OrdinalIgnoreCase))
        {
            throw new SqlException($"unknown table option: {written}");
        }

        return true;
    }

    private sealed record TableOptions(bool IsWithoutRowId, bool IsStrict);
}

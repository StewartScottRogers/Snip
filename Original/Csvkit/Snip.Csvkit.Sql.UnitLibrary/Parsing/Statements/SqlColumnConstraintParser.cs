using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Lexing;
using Snip.Csvkit.Sql.Parsing.Expressions;

namespace Snip.Csvkit.Sql.Parsing.Statements;

/// <summary>
/// One column constraint (sqlite.org <c>syntax/column-constraint.html</c>): <c>PRIMARY KEY [ASC|DESC] [ON CONFLICT ...]
/// [AUTOINCREMENT]</c>, <c>NOT NULL [ON CONFLICT ...]</c>, <c>UNIQUE [ON CONFLICT ...]</c>, <c>CHECK (expr)</c>,
/// <c>DEFAULT ...</c>, <c>COLLATE name</c>, <c>REFERENCES ...</c> and <c>[GENERATED ALWAYS] AS (expr) [STORED|VIRTUAL]</c>.
/// Two more parse and leave no node, as they change nothing SQLite enforces here: <c>NULL [ON CONFLICT ...]</c>, and a
/// <c>[NOT] DEFERRABLE [INITIALLY DEFERRED|IMMEDIATE]</c> standing alone (observed: both are accepted anywhere in the list).
/// </summary>
internal static class SqlColumnConstraintParser
{
    private static readonly Dictionary<string, Func<SqlStatementParser, string, string?, SqlColumnConstraint?>> ConstraintsByKeyword = new(StringComparer.Ordinal)
    {
        ["PRIMARY"] = (parser, _, name) => ParsePrimaryKey(parser, name),
        ["NOT"] = (parser, _, name) => ParseNot(parser, name),
        ["NULL"] = (parser, _, _) => ParseNull(parser),
        ["UNIQUE"] = (parser, _, name) => ParseUnique(parser, name),
        ["CHECK"] = (parser, _, name) => ParseCheck(parser, name),
        ["DEFAULT"] = (parser, _, name) => ParseDefault(parser, name),
        ["COLLATE"] = (parser, _, name) => ParseCollate(parser, name),
        ["REFERENCES"] = (parser, _, name) => new SqlReferencesColumnConstraint(name, SqlForeignKeyClauseParser.Parse(parser.Cursor)),
        ["GENERATED"] = ParseGeneratedAlways,
        ["AS"] = (parser, column, name) => ParseGenerated(parser, column, name),
        ["DEFERRABLE"] = (parser, _, _) => SkipDeferrable(parser),
    };

    /// <summary>Parses the column constraint at the cursor, if one starts there.</summary>
    /// <param name="parser">The statement parser.</param>
    /// <param name="column">The column's name, for the generated column error.</param>
    /// <param name="name">The name given by the last <c>CONSTRAINT name</c>, or null.</param>
    /// <param name="constraint">The constraint, or null for one that leaves no node.</param>
    /// <returns>False when no column constraint starts at the cursor.</returns>
    internal static bool TryParse(SqlStatementParser parser, string column, string? name, out SqlColumnConstraint? constraint)
    {
        SqlToken token = parser.Cursor.Current;
        if (token.Kind == SqlTokenKind.Keyword && ConstraintsByKeyword.TryGetValue(token.Value, out Func<SqlStatementParser, string, string?, SqlColumnConstraint?>? parse))
        {
            constraint = parse(parser, column, name);
            return true;
        }

        constraint = null;
        return false;
    }

    private static SqlPrimaryKeyColumnConstraint ParsePrimaryKey(SqlStatementParser parser, string? name)
    {
        parser.Cursor.Advance();
        parser.Cursor.ExpectKeyword("KEY");
        SqlSortDirection direction = parser.Expressions.ParseSortDirection();
        SqlConflictResolution? onConflict = SqlStatementTerms.TakeOnConflict(parser.Cursor);
        return new SqlPrimaryKeyColumnConstraint(name, direction, onConflict, parser.Cursor.TryTakeKeyword("AUTOINCREMENT"));
    }

    /// <summary><c>NOT NULL [ON CONFLICT ...]</c>, or <c>NOT DEFERRABLE ...</c>; anything else after NOT is a syntax error at it (observed).</summary>
    private static SqlColumnConstraint? ParseNot(SqlStatementParser parser, string? name)
    {
        parser.Cursor.Advance();
        if (parser.Cursor.IsKeyword("DEFERRABLE"))
        {
            return SkipDeferrable(parser);
        }

        parser.Cursor.ExpectKeyword("NULL");
        return new SqlNotNullColumnConstraint(name, SqlStatementTerms.TakeOnConflict(parser.Cursor));
    }

    private static SqlColumnConstraint? ParseNull(SqlStatementParser parser)
    {
        parser.Cursor.Advance();
        SqlStatementTerms.TakeOnConflict(parser.Cursor);
        return null;
    }

    /// <summary>A <c>DEFERRABLE [INITIALLY ...]</c> standing alone, the cursor on DEFERRABLE.</summary>
    private static SqlColumnConstraint? SkipDeferrable(SqlStatementParser parser)
    {
        SqlForeignKeyClauseParser.SkipDeferrable(parser.Cursor);
        return null;
    }

    private static SqlUniqueColumnConstraint ParseUnique(SqlStatementParser parser, string? name)
    {
        parser.Cursor.Advance();
        return new SqlUniqueColumnConstraint(name, SqlStatementTerms.TakeOnConflict(parser.Cursor));
    }

    /// <summary><c>CHECK (expr)</c>; unlike a table's CHECK, a column's takes no ON CONFLICT (observed: a syntax error at ON).</summary>
    private static SqlCheckColumnConstraint ParseCheck(SqlStatementParser parser, string? name)
    {
        parser.Cursor.Advance();
        (SqlExpression condition, string text) = SqlStatementTerms.ParseCheckCondition(parser);
        return new SqlCheckColumnConstraint(name, condition, text);
    }

    private static SqlDefaultColumnConstraint ParseDefault(SqlStatementParser parser, string? name)
    {
        parser.Cursor.Advance();
        return new SqlDefaultColumnConstraint(name, SqlDefaultValueParser.Parse(parser));
    }

    private static SqlCollateColumnConstraint ParseCollate(SqlStatementParser parser, string? name)
    {
        parser.Cursor.Advance();
        return new SqlCollateColumnConstraint(name, SqlTypeNameParser.TakeNameOrString(parser.Cursor));
    }

    /// <summary><c>GENERATED ALWAYS AS ...</c>: at a constraint's place, GENERATED must be followed by ALWAYS and AS.</summary>
    private static SqlGeneratedColumnConstraint ParseGeneratedAlways(SqlStatementParser parser, string column, string? name)
    {
        parser.Cursor.Advance();
        parser.Cursor.ExpectKeyword("ALWAYS");
        return ParseGenerated(parser, column, name);
    }

    /// <summary>
    /// <c>AS (expr) [STORED|VIRTUAL]</c>. The word after the parentheses may be any name, compared as written ignoring
    /// ASCII case; any but STORED or VIRTUAL (a quoted <c>"stored"</c> too) is <c>error in generated column "&lt;column&gt;"</c>,
    /// and a 'string' is a syntax error at it (observed).
    /// </summary>
    private static SqlGeneratedColumnConstraint ParseGenerated(SqlStatementParser parser, string column, string? name)
    {
        parser.Cursor.ExpectKeyword("AS");
        SqlExpression expression = SqlStatementTerms.ParseParenthesized(parser);
        if (!parser.Cursor.IsName)
        {
            return new SqlGeneratedColumnConstraint(name, expression, false);
        }

        string written = parser.Cursor.Advance().Text;
        if (string.Equals(written, "STORED", StringComparison.OrdinalIgnoreCase))
        {
            return new SqlGeneratedColumnConstraint(name, expression, true);
        }

        return string.Equals(written, "VIRTUAL", StringComparison.OrdinalIgnoreCase)
            ? new SqlGeneratedColumnConstraint(name, expression, false)
            : throw new SqlException($"error in generated column \"{column}\"");
    }
}

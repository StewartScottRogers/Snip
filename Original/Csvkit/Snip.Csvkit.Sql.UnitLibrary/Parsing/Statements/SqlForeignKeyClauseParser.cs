using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Lexing;
using Snip.Csvkit.Sql.Parsing.Expressions;

namespace Snip.Csvkit.Sql.Parsing.Statements;

/// <summary>
/// The foreign key clause (sqlite.org <c>syntax/foreign-key-clause.html</c>): <c>REFERENCES table [(column, ...)]</c>
/// then any number of <c>ON DELETE|UPDATE action</c> and <c>MATCH name</c>. Only the table and columns are kept
/// (<see cref="SqlForeignKeyReference"/>). Observed beyond the page: <c>ON INSERT action</c> is accepted too, and a
/// column written with <c>COLLATE</c>, <c>ASC</c> or <c>DESC</c> is <c>syntax error after column name "&lt;name&gt;"</c>.
/// </summary>
internal static class SqlForeignKeyClauseParser
{
    private static readonly HashSet<string> RefArgEvents = new(StringComparer.Ordinal) { "DELETE", "UPDATE", "INSERT" };

    /// <summary>Parses the clause at the cursor's <c>REFERENCES</c>.</summary>
    /// <param name="cursor">The cursor.</param>
    /// <returns>The parent table and key.</returns>
    internal static SqlForeignKeyReference Parse(SqlTokenCursor cursor)
    {
        cursor.ExpectKeyword("REFERENCES");
        string table = SqlStatementTerms.TakeName(cursor);
        SqlList<string> columns = cursor.IsSymbol("(") ? TakeColumnNames(cursor) : [];
        while (TrySkipRefArg(cursor))
        {
        }

        return new SqlForeignKeyReference(table, columns);
    }

    /// <summary>
    /// Takes <c>(name, ...)</c> of a foreign key's child or parent columns, or of a view's: names only, though SQLite reads a
    /// <c>COLLATE</c> and a direction after each to refuse them.
    /// </summary>
    /// <param name="cursor">The cursor.</param>
    /// <returns>The names.</returns>
    internal static SqlList<string> TakeColumnNames(SqlTokenCursor cursor)
    {
        cursor.ExpectSymbol("(");
        List<string> names = [TakeColumnName(cursor)];
        while (cursor.TryTakeSymbol(","))
        {
            names.Add(TakeColumnName(cursor));
        }

        cursor.ExpectSymbol(")");
        return new SqlList<string>(names);
    }

    /// <summary>
    /// Takes an optional <c>[NOT] DEFERRABLE [INITIALLY DEFERRED|INITIALLY IMMEDIATE]</c> at the cursor's <c>NOT</c> or
    /// <c>DEFERRABLE</c>. Foreign keys are not enforced here, so nothing of it is kept.
    /// </summary>
    /// <param name="cursor">The cursor.</param>
    internal static void SkipDeferrable(SqlTokenCursor cursor)
    {
        cursor.TryTakeKeyword("NOT");
        cursor.ExpectKeyword("DEFERRABLE");
        if (cursor.TryTakeKeyword("INITIALLY") && !cursor.TryTakeKeyword("DEFERRED"))
        {
            cursor.ExpectKeyword("IMMEDIATE");
        }
    }

    private static string TakeColumnName(SqlTokenCursor cursor)
    {
        string name = SqlStatementTerms.TakeName(cursor);
        bool hasCollation = cursor.TryTakeKeyword("COLLATE");
        if (hasCollation)
        {
            SqlTypeNameParser.TakeNameOrString(cursor);
        }

        bool hasDirection = cursor.TryTakeKeyword("ASC") || cursor.TryTakeKeyword("DESC");
        if (hasCollation || hasDirection)
        {
            throw new SqlException($"syntax error after column name \"{name}\"");
        }

        return name;
    }

    /// <summary>Takes one <c>MATCH name</c> or <c>ON DELETE|UPDATE|INSERT action</c>, if one is at the cursor.</summary>
    private static bool TrySkipRefArg(SqlTokenCursor cursor)
    {
        if (cursor.TryTakeKeyword("MATCH"))
        {
            SqlStatementTerms.TakeName(cursor);
            return true;
        }

        if (!cursor.TryTakeKeyword("ON"))
        {
            return false;
        }

        if (cursor.Current.Kind != SqlTokenKind.Keyword || !RefArgEvents.Contains(cursor.Current.Value))
        {
            throw cursor.SyntaxError();
        }

        cursor.Advance();
        SkipAction(cursor);
        return true;
    }

    /// <summary><c>SET NULL</c>, <c>SET DEFAULT</c>, <c>CASCADE</c>, <c>RESTRICT</c> or <c>NO ACTION</c>.</summary>
    private static void SkipAction(SqlTokenCursor cursor)
    {
        if (cursor.TryTakeKeyword("SET"))
        {
            if (!cursor.TryTakeKeyword("NULL"))
            {
                cursor.ExpectKeyword("DEFAULT");
            }
        }
        else if (cursor.TryTakeKeyword("NO"))
        {
            cursor.ExpectKeyword("ACTION");
        }
        else if (!cursor.TryTakeKeyword("CASCADE"))
        {
            cursor.ExpectKeyword("RESTRICT");
        }
    }
}

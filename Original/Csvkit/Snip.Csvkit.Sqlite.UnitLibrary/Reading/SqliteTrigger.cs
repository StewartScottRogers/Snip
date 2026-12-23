using Snip.Csvkit.Sql;
using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Execution.Statements;
using Snip.Csvkit.Sql.Lexing;

namespace Snip.Csvkit.Sqlite.Reading;

/// <summary>Reads the schema rows of triggers, which the session holds but does not run (ADR-0311).</summary>
internal static class SqliteTrigger
{
    // How SQLite stores every trigger, whatever was written before its name (observed).
    private const string TextStart = "CREATE TRIGGER ";

    /// <summary>
    /// The trigger of a schema row, or null when the row is not a trigger's, contradicts its own text, or names no table or
    /// view the session holds. The text's body is not looked at: it goes back to the file as it was.
    /// </summary>
    /// <param name="entry">The schema row.</param>
    /// <param name="catalogue">The session's catalogue, with every table and view loaded.</param>
    internal static SqlTrigger? Find(SqliteSchemaEntry entry, SqlCatalogue catalogue) =>
        TextOf(entry) is string sql
        && IsOnItsTable(entry, sql)
        && FindTableOrView(entry.TableName, catalogue) is SqlTableOrView on
            ? new SqlTrigger(SqlCatalogue.MainSchema, entry.Name, on, entry.TableName, sql)
            : null;

    private static string? TextOf(SqliteSchemaEntry entry) => entry is { Type: "trigger", RootPage: 0 } ? entry.Sql : null;

    // Observed: SQLite allows no trigger on a table of its own.
    private static SqlTableOrView? FindTableOrView(string name, SqlCatalogue catalogue) =>
        SqlSchemaNames.IsReserved(name) ? null : catalogue.FindTableOrView(new SqlQualifiedName(SqlCatalogue.MainSchema, name));

    private static bool IsOnItsTable(SqliteSchemaEntry entry, string sql)
    {
        if (!sql.StartsWith(TextStart, StringComparison.Ordinal))
        {
            return false;
        }

        try
        {
            SqlToken[] tokens = [.. SqlLexer.Tokenize(sql).Where(token => token.Kind is not (SqlTokenKind.Comment or SqlTokenKind.EndOfInput))];
            return IsKeyword(tokens[^1], "END")
                && SqlNameComparer.Instance.Equals(tokens[2].Value, entry.Name)
                && SqlNameComparer.Instance.Equals(TableNamedIn(tokens), entry.TableName);
        }
        catch (SqlException)
        {
            return false;
        }
    }

    // lang_createtrigger.html: only the event and its columns' names come before ON, which is no name unless it is quoted.
    private static string? TableNamedIn(SqlToken[] tokens)
    {
        int on = Array.FindIndex(tokens, 3, token => IsKeyword(token, "ON"));

        // END is the last token, so there is one after ON, but not always two more.
        bool hasSchema = on >= 0 && on + 3 < tokens.Length && tokens[on + 2].Text == ".";
        return on < 0 ? null : tokens[on + (hasSchema ? 3 : 1)].Value;
    }

    private static bool IsKeyword(SqlToken token, string keyword) => token.Kind == SqlTokenKind.Keyword && token.Value == keyword;
}

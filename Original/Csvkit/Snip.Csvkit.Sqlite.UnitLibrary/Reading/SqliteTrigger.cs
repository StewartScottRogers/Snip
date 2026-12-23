using Snip.Csvkit.Sql;
using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Execution.Statements;
using Snip.Csvkit.Sql.Lexing;

namespace Snip.Csvkit.Sqlite.Reading;

/// <summary>A trigger of the file, which the session neither holds nor runs.</summary>
/// <param name="Entry">Its schema row.</param>
/// <param name="On">The session's table or view it is on.</param>
/// <param name="ContentsAsRead">That table's contents as the file has them; null for a view.</param>
internal sealed record SqliteTrigger(SqliteSchemaEntry Entry, SqlSchemaObject On, SqlTableContents? ContentsAsRead)
{
    // How SQLite stores every trigger, whatever was written before its name (observed).
    private const string TextStart = "CREATE TRIGGER ";

    /// <summary>
    /// The trigger of a schema row, or null when the row is not a trigger's, contradicts its own text, or names no table or
    /// view the session holds. The text's body is not looked at: it goes back to the file as it was.
    /// </summary>
    /// <param name="entry">The schema row.</param>
    /// <param name="tablesAndViews">The session's tables and views by name.</param>
    /// <param name="catalogue">The session's catalogue.</param>
    internal static SqliteTrigger? Find(SqliteSchemaEntry entry, IReadOnlyDictionary<string, SqlSchemaObject> tablesAndViews, SqlCatalogue catalogue) =>
        entry is { Type: "trigger", RootPage: 0 }
        && IsOnItsTable(entry)
        && tablesAndViews.TryGetValue(entry.TableName, out SqlSchemaObject? on)
            ? new SqliteTrigger(entry, on, ContentsOf(on, catalogue))
            : null;

    /// <summary>
    /// Whether a statement has written to the table since it was read, so that the trigger may have had to run. A row
    /// written and deleted again counts, and so does a write that was rolled back.
    /// </summary>
    internal bool MayHaveBeenDue(SqlCatalogue catalogue) => !ReferenceEquals(ContentsOf(On, catalogue), ContentsAsRead);

    // The catalogue makes a table's contents again only after a write to it.
    private static SqlTableContents? ContentsOf(SqlSchemaObject on, SqlCatalogue catalogue)
    {
        catalogue.TryFindTable(new SqlQualifiedName(SqlCatalogue.MainSchema, on.Name), out SqlTableContents? contents);
        return contents;
    }

    private static bool IsOnItsTable(SqliteSchemaEntry entry)
    {
        if (entry.Sql is null || !entry.Sql.StartsWith(TextStart, StringComparison.Ordinal))
        {
            return false;
        }

        try
        {
            SqlToken[] tokens = [.. SqlLexer.Tokenize(entry.Sql).Where(token => token.Kind is not (SqlTokenKind.Comment or SqlTokenKind.EndOfInput))];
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

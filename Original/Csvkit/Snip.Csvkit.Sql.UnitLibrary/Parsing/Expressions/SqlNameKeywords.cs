using Snip.Csvkit.Sql.Lexing;

namespace Snip.Csvkit.Sql.Parsing.Expressions;

/// <summary>
/// The keywords SQLite accepts where a name is expected, such as a column called <c>key</c> or a function called
/// <c>replace</c> (sqlite.org <c>quirks.html</c> section 9, "Keywords Can Often Be Used As Identifiers"; the page names
/// no list). The list was observed from the pinned sqlite3 3.50.4 shell: each of the 147 keywords of <c>lang_keywords.html</c>
/// was tried as <c>t.keyword</c>, and these are the ones it took as a column name. Where an expression starts,
/// <c>CAST</c>, <c>RAISE</c>, <c>CURRENT_DATE</c>, <c>CURRENT_TIME</c> and <c>CURRENT_TIMESTAMP</c> keep their own
/// meaning first.
/// </summary>
public static class SqlNameKeywords
{
    private static readonly HashSet<string> Keywords = new(StringComparer.Ordinal)
    {
        "ABORT", "ACTION", "AFTER", "ALWAYS", "ANALYZE", "ASC", "ATTACH", "BEFORE", "BEGIN", "BY", "CASCADE", "CAST",
        "COLUMN", "CONFLICT", "CROSS", "CURRENT", "CURRENT_DATE", "CURRENT_TIME", "CURRENT_TIMESTAMP", "DATABASE",
        "DEFERRED", "DESC", "DETACH", "DO", "EACH", "END", "EXCLUDE", "EXCLUSIVE", "EXPLAIN", "FAIL", "FILTER", "FIRST",
        "FOLLOWING", "FOR", "FULL", "GENERATED", "GLOB", "GROUPS", "IF", "IGNORE", "IMMEDIATE", "INDEXED", "INITIALLY",
        "INNER", "INSTEAD", "KEY", "LAST", "LEFT", "LIKE", "MATCH", "MATERIALIZED", "NATURAL", "NO", "NULLS", "OF",
        "OFFSET", "OTHERS", "OUTER", "OVER", "PARTITION", "PLAN", "PRAGMA", "PRECEDING", "QUERY", "RAISE", "RANGE",
        "RECURSIVE", "REGEXP", "REINDEX", "RELEASE", "RENAME", "REPLACE", "RESTRICT", "RIGHT", "ROLLBACK", "ROW", "ROWS",
        "SAVEPOINT", "TEMP", "TEMPORARY", "TIES", "TRIGGER", "UNBOUNDED", "VACUUM", "VIEW", "VIRTUAL", "WINDOW", "WITH",
        "WITHOUT",
    };

    /// <summary>The number of keywords that can stand as a name.</summary>
    public static int Count => Keywords.Count;

    /// <summary>True when <paramref name="token"/> can stand as a name: an identifier, or one of these keywords.</summary>
    /// <param name="token">The token.</param>
    /// <returns>Whether it can.</returns>
    public static bool IsName(SqlToken token)
    {
        ArgumentNullException.ThrowIfNull(token);
        return token.Kind == SqlTokenKind.Identifier || (token.Kind == SqlTokenKind.Keyword && Keywords.Contains(token.Value));
    }
}

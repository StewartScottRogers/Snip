using System.Collections.Frozen;

namespace Snip.Csvkit.Agatesql.Dialects.Sqlite;

/// <summary>
/// SQLAlchemy 2.1.10's <c>SQLiteIdentifierPreparer.reserved_words</c> (<c>lib/sqlalchemy/dialects/sqlite/base.py</c>
/// lines 2015-2134), which replace the generic list for the <c>sqlite</c> dialect.
/// </summary>
internal static class SqliteReservedWords
{
    /// <summary>Gets the reserved words, in lower case.</summary>
    public static FrozenSet<string> Words { get; } = FrozenSet.Create(
        StringComparer.Ordinal,
        "add", "after", "all", "alter", "analyze", "and", "as", "asc", "attach", "autoincrement", "before",
        "begin", "between", "by", "cascade", "case", "cast", "check", "collate", "column", "commit", "conflict",
        "constraint", "create", "cross", "current_date", "current_time", "current_timestamp", "database",
        "default", "deferrable", "deferred", "delete", "desc", "detach", "distinct", "drop", "each", "else", "end",
        "escape", "except", "exclusive", "exists", "explain", "false", "fail", "for", "foreign", "from", "full",
        "glob", "group", "having", "if", "ignore", "immediate", "in", "index", "indexed", "initially", "inner",
        "insert", "instead", "intersect", "into", "is", "isnull", "join", "key", "left", "like", "limit", "match",
        "natural", "not", "notnull", "null", "of", "offset", "on", "or", "order", "outer", "plan", "pragma",
        "primary", "query", "raise", "references", "reindex", "rename", "replace", "restrict", "right", "rollback",
        "row", "select", "set", "table", "temp", "temporary", "then", "to", "transaction", "trigger", "true",
        "union", "unique", "update", "using", "vacuum", "values", "view", "virtual", "when", "where");
}

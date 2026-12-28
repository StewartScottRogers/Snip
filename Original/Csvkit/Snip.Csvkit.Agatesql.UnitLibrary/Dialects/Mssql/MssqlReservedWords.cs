using System.Collections.Frozen;

namespace Snip.Csvkit.Agatesql.Dialects.Mssql;

/// <summary>
/// SQLAlchemy 2.1.10's <c>RESERVED_WORDS</c> for SQL Server (<c>lib/sqlalchemy/dialects/mssql/base.py</c> lines
/// 1033-1214), which <c>MSIdentifierPreparer.reserved_words</c> (line 2917) takes in place of the generic list.
/// </summary>
internal static class MssqlReservedWords
{
    /// <summary>Gets the reserved words, in lower case.</summary>
    public static FrozenSet<string> Words { get; } = FrozenSet.Create(
        StringComparer.Ordinal,
        "add", "all", "alter", "and", "any", "as", "asc", "authorization", "backup", "begin", "between",
        "break", "browse", "bulk", "by", "cascade", "case", "check", "checkpoint", "close", "clustered",
        "coalesce", "collate", "column", "commit", "compute", "constraint", "contains", "containstable",
        "continue", "convert", "create", "cross", "current", "current_date", "current_time",
        "current_timestamp", "current_user", "cursor", "database", "dbcc", "deallocate", "declare",
        "default", "delete", "deny", "desc", "disk", "distinct", "distributed", "double", "drop", "dump",
        "else", "end", "errlvl", "escape", "except", "exec", "execute", "exists", "exit", "external",
        "fetch", "file", "fillfactor", "for", "foreign", "freetext", "freetexttable", "from", "full",
        "function", "goto", "grant", "group", "having", "holdlock", "identity", "identity_insert",
        "identitycol", "if", "in", "index", "inner", "insert", "intersect", "into", "is", "join", "key",
        "kill", "left", "like", "lineno", "load", "merge", "national", "nocheck", "nonclustered", "not",
        "null", "nullif", "of", "off", "offsets", "on", "open", "opendatasource", "openquery",
        "openrowset", "openxml", "option", "or", "order", "outer", "over", "percent", "pivot", "plan",
        "precision", "primary", "print", "proc", "procedure", "public", "raiserror", "read", "readtext",
        "reconfigure", "references", "replication", "restore", "restrict", "return", "revert", "revoke",
        "right", "rollback", "rowcount", "rowguidcol", "rule", "save", "schema", "securityaudit", "select",
        "session_user", "set", "setuser", "shutdown", "some", "statistics", "system_user", "table",
        "tablesample", "textsize", "then", "to", "top", "tran", "transaction", "trigger", "truncate",
        "tsequal", "union", "unique", "unpivot", "update", "updatetext", "use", "user", "values",
        "varying", "view", "waitfor", "when", "where", "while", "with", "writetext");
}

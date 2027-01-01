using System.Collections.Frozen;

namespace Snip.Csvkit.Agatesql.Dialects.Oracle;

/// <summary>
/// SQLAlchemy 2.1.10's <c>RESERVED_WORDS</c> for Oracle (<c>lib/sqlalchemy/dialects/oracle/base.py</c> lines
/// 1071-1081), which <c>OracleIdentifierPreparer.reserved_words</c> (line 2050) takes, in lower case, in place of the
/// generic list.
/// </summary>
internal static class OracleReservedWords
{
    /// <summary>Gets the reserved words, in lower case.</summary>
    public static FrozenSet<string> Words { get; } = FrozenSet.Create(
        StringComparer.Ordinal,
        "share", "raw", "drop", "between", "from", "desc", "option", "prior", "long", "then", "default",
        "alter", "is", "into", "minus", "integer", "number", "grant", "identified", "all", "to", "order",
        "on", "float", "date", "having", "cluster", "nowait", "resource", "any", "table", "index", "for",
        "update", "where", "check", "smallint", "with", "delete", "by", "asc", "revoke", "like", "size",
        "rename", "nocompress", "null", "group", "values", "as", "in", "view", "exclusive", "compress",
        "synonym", "select", "insert", "exists", "not", "trigger", "else", "create", "intersect",
        "pctfree", "distinct", "user", "connect", "set", "mode", "of", "unique", "varchar2", "varchar",
        "lock", "or", "char", "decimal", "union", "public", "and", "start", "uid", "comment", "current",
        "level");
}

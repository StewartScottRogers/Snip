using System.Collections.Frozen;

namespace Snip.Csvkit.Agatesql.Dialects.Postgresql;

/// <summary>
/// SQLAlchemy 2.1.10's PostgreSQL <c>RESERVED_WORDS</c> (<c>lib/sqlalchemy/dialects/postgresql/base.py</c> lines
/// 2005-2108), which <c>PGIdentifierPreparer.reserved_words</c> (line 3334) takes in place of the generic list.
/// </summary>
internal static class PostgresqlReservedWords
{
    /// <summary>Gets the reserved words, in lower case.</summary>
    public static FrozenSet<string> Words { get; } = FrozenSet.Create(
        StringComparer.Ordinal,
        "all", "analyse", "analyze", "and", "any", "array", "as", "asc", "asymmetric", "authorization", "between",
        "binary", "both", "case", "cast", "check", "collate", "column", "constraint", "create", "cross",
        "current_catalog", "current_date", "current_role", "current_schema", "current_time", "current_timestamp",
        "current_user", "default", "deferrable", "desc", "distinct", "do", "else", "end", "except", "false",
        "fetch", "for", "foreign", "freeze", "from", "full", "grant", "group", "having", "ilike", "in", "initially",
        "inner", "intersect", "into", "is", "isnull", "join", "leading", "left", "like", "limit", "localtime",
        "localtimestamp", "natural", "new", "not", "notnull", "null", "of", "off", "offset", "old", "on", "only",
        "or", "order", "outer", "over", "overlaps", "placing", "primary", "references", "returning", "right",
        "select", "session_user", "similar", "some", "symmetric", "table", "then", "to", "trailing", "true",
        "union", "unique", "user", "using", "variadic", "verbose", "when", "where", "window", "with");
}

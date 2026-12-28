using Snip.Csvkit.Agatesql.Compiling;

namespace Snip.Csvkit.Agatesql.Dialects.Mssql;

/// <summary>
/// SQLAlchemy 2.1.10's <c>MSIdentifierPreparer</c> (<c>dialects/mssql/base.py</c> lines 2916-2943): names in square
/// brackets, <c>]</c> doubled (<c>_escape_identifier</c>, lines 2927-2928, which the generic preparer's escaping of the
/// closing quote already does), and a schema read as <c>database.owner</c>.
/// </summary>
internal sealed class MssqlIdentifierPreparer()
    : SqlIdentifierPreparer(MssqlReservedWords.Words, "[", "]")
{
    /// <summary>
    /// Ports <c>quote_schema</c> (lines 2933-2943): the schema split into a database and an owner, each quoted by itself
    /// and joined by a dot. A schema that is nothing but dots and brackets gives an empty string.
    /// </summary>
    /// <param name="schema">The schema name.</param>
    /// <returns>The schema as DDL writes it.</returns>
    /// <exception cref="SqlCompileException">A part to be quoted holds one of SQLAlchemy's placeholder tokens.</exception>
    public override string QuoteSchema(string schema)
    {
        ArgumentNullException.ThrowIfNull(schema);

        // _schema_elements, lines 3037-3038: a schema-translate token is left whole.
        if (schema.StartsWith("__[SCHEMA_", StringComparison.Ordinal))
        {
            return Quote(schema);
        }

        List<string> parts = MssqlSchemaSplitter.Split(schema);
        if (parts.Count == 0)
        {
            return string.Empty;
        }

        string owner = parts[^1];
        string database = QuoteDatabase(string.Join('.', parts.Take(parts.Count - 1)));
        if (database.Length == 0)
        {
            return owner.Length == 0 ? string.Empty : Quote(owner);
        }

        return database + "." + Quote(owner);
    }

    /// <summary>
    /// Lines 3069-3073 and 2937-2942: a database part that holds <c>]</c> and later <c>[</c> between its first and last
    /// characters, on its first line, is written as it is, unquoted; any other loses its outer brackets and is quoted as
    /// a name, or gives an empty string, for no database, when nothing is left.
    /// </summary>
    private string QuoteDatabase(string database)
    {
        if (database.Length > 2 && HasInnerBrackets(database.AsSpan(1, database.Length - 2)))
        {
            return database;
        }

        string name = database.TrimStart('[').TrimEnd(']');
        return name.Length == 0 ? string.Empty : Quote(name);
    }

    /// <summary>
    /// <c>re.match(r".*\].*\[.*", ...)</c> (line 3070): a <c>]</c> and later a <c>[</c>, both before the first newline,
    /// which <c>.</c> does not match.
    /// </summary>
    private static bool HasInnerBrackets(ReadOnlySpan<char> inner)
    {
        int end = inner.IndexOf('\n');
        ReadOnlySpan<char> line = end < 0 ? inner : inner[..end];
        int closing = line.IndexOf(']');
        return closing >= 0 && line[closing..].Contains('[');
    }
}

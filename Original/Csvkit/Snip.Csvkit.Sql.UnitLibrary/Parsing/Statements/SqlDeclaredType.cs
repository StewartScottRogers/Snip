using System.Text;

namespace Snip.Csvkit.Sql.Parsing.Statements;

/// <summary>
/// The declared type SQLite keeps for a column from the type name as written (<see cref="Ast.Statements.SqlColumnDefinition.TypeName"/>):
/// what its affinity (<c>datatype3.html</c> section 3.1) and <c>PRAGMA table_info</c> read. No page states it; it was
/// observed from the pinned sqlite3 3.50.4 shell, in three steps:
/// <list type="number">
/// <item>A type ending in <c>GENERATED ALWAYS</c> (any case, white space between and before) loses those words, the
/// rest of a generated column's spelling: <c>INT GENERATED ALWAYS</c> is <c>INT</c>, <c>xgenerated always</c> is <c>x</c>.</item>
/// <item>A type that starts with a quote (<c>' " ` [</c>) and has no other quote before its last character loses its
/// first and last characters: <c>"b"</c> is <c>b</c>, <c>[my] two</c> is <c>my] tw</c>.</item>
/// <item>A type that still starts with a quote is the text of its first quoted name, a doubled quote standing for one:
/// <c>'my type' "two"</c> is <c>my type</c>, and <c>"x" 'text'</c> has numeric affinity, not text.</item>
/// </list>
/// </summary>
public static class SqlDeclaredType
{
    private const string Always = "ALWAYS";

    private const string Generated = "GENERATED";

    private const string Quotes = "'\"`[";

    private static readonly char[] WhiteSpace = [' ', '\t', '\n', '\v', '\f', '\r'];

    /// <summary>Gives the declared type SQLite keeps for <paramref name="typeName"/>.</summary>
    /// <param name="typeName">The type name exactly as written, or empty.</param>
    /// <returns>The declared type.</returns>
    public static string Of(string typeName)
    {
        ArgumentNullException.ThrowIfNull(typeName);
        string type = WithoutGeneratedAlways(typeName);
        if (type.Length >= 2 && IsQuote(type[0]) && type.AsSpan(1, type.Length - 2).IndexOfAny(Quotes) < 0)
        {
            type = type[1..^1];
        }

        return type.Length > 0 && IsQuote(type[0]) ? FirstQuotedName(type) : type;
    }

    private static string WithoutGeneratedAlways(string type)
    {
        if (!type.EndsWith(Always, StringComparison.OrdinalIgnoreCase))
        {
            return type;
        }

        string rest = type[..^Always.Length].TrimEnd(WhiteSpace);
        return rest.EndsWith(Generated, StringComparison.OrdinalIgnoreCase) ? rest[..^Generated.Length].TrimEnd(WhiteSpace) : type;
    }

    private static bool IsQuote(char character) => Quotes.Contains(character, StringComparison.Ordinal);

    /// <summary>The text inside the quote that opens <paramref name="type"/>, up to its closing quote or the end.</summary>
    private static string FirstQuotedName(string type)
    {
        char close = type[0] == '[' ? ']' : type[0];
        StringBuilder name = new();
        for (int index = 1; index < type.Length; index++)
        {
            if (type[index] == close)
            {
                if (index + 1 >= type.Length || type[index + 1] != close)
                {
                    break;
                }

                index++;
            }

            name.Append(type[index]);
        }

        return name.ToString();
    }
}

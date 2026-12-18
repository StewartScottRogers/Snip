using System.Buffers;
using Snip.Csvkit.Agatesql.Schema;

namespace Snip.Csvkit.Agatesql.Compiling;

/// <summary>
/// SQLAlchemy 2.1.10's <c>IdentifierPreparer</c> (<c>compiler.py</c> lines 8137-8592): quotes a table, schema or
/// column name when it is a reserved word, starts with a digit or <c>$</c>, holds a character outside
/// <c>[A-Z0-9_$]</c> or is not all lower case. A dialect passes its own reserved words and quote characters, or
/// overrides a method, as SQLAlchemy's dialect preparers subclass this one.
/// </summary>
/// <param name="reservedWords">The lower-case reserved words (<c>reserved_words</c>).</param>
/// <param name="initialQuote">The character that opens a quoted name (<c>initial_quote</c>, default <c>"</c>).</param>
/// <param name="finalQuote">The character that closes it (<c>final_quote</c>, default the opening one).</param>
/// <param name="doublePercents">Whether <c>%</c> is doubled in a quoted name, as for the <c>format</c> and <c>pyformat</c> parameter styles (<c>_double_percents</c>).</param>
public class SqlIdentifierPreparer(IReadOnlySet<string> reservedWords, string initialQuote = "\"", string? finalQuote = null, bool doublePercents = false)
{
    /// <summary>
    /// The characters of <c>[A-Z0-9_$]</c> under <c>re.I</c>: with Unicode case folding the letters also take U+0130,
    /// U+0131, U+017F and U+212A, which fold to ASCII letters.
    /// </summary>
    private static readonly SearchValues<char> LegalCharacters =
        SearchValues.Create("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789_$\u0130\u0131\u017F\u212A");

    /// <summary>Gets the lower-case reserved words (<c>reserved_words</c>).</summary>
    public IReadOnlySet<string> ReservedWords { get; } = reservedWords;

    /// <summary>Gets the opening quote (<c>initial_quote</c>).</summary>
    public string InitialQuote { get; } = initialQuote;

    /// <summary>Gets the closing quote (<c>final_quote</c>).</summary>
    public string FinalQuote { get; } = finalQuote ?? initialQuote;

    /// <summary>
    /// Ports <c>format_table</c> (lines 8508-8526): the quoted table name, after the quoted schema and a dot when the
    /// table has a non-empty schema.
    /// </summary>
    /// <param name="table">The table.</param>
    /// <returns>The table's name as DDL writes it.</returns>
    public virtual string FormatTable(SqlTable table)
    {
        ArgumentNullException.ThrowIfNull(table);
        string result = Quote(table.Name);
        return string.IsNullOrEmpty(table.Schema) ? result : QuoteSchema(table.Schema) + "." + result;
    }

    /// <summary>Ports <c>format_column</c> without a table (lines 8547-8577): the quoted column name.</summary>
    /// <param name="column">The column.</param>
    /// <returns>The column's name as DDL writes it.</returns>
    public virtual string FormatColumn(SqlColumn column)
    {
        ArgumentNullException.ThrowIfNull(column);
        return Quote(column.Name);
    }

    /// <summary>Ports <c>quote_schema</c> (lines 8343-8356): the schema quoted as any name.</summary>
    /// <param name="schema">The schema name.</param>
    /// <returns>The schema as DDL writes it.</returns>
    public virtual string QuoteSchema(string schema) => Quote(schema);

    /// <summary>Ports <c>quote</c> (lines 8358-8380): the name, quoted when <see cref="RequiresQuotes"/> says so.</summary>
    /// <param name="identifier">The name.</param>
    /// <returns>The name as DDL writes it.</returns>
    public virtual string Quote(string identifier) => RequiresQuotes(identifier) ? QuoteIdentifier(identifier) : identifier;

    /// <summary>
    /// Ports <c>_requires_quotes</c> (lines 8322-8336): a blank name, a reserved word in lower case, a first character
    /// in <c>0-9</c> or <c>$</c>, a character <c>LEGAL_CHARACTERS</c> refuses, or a name that is not its own lower case.
    /// </summary>
    /// <param name="value">The name.</param>
    /// <returns><see langword="true"/> when the name must be quoted.</returns>
    public virtual bool RequiresQuotes(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (value.Length == 0)
        {
            return true;
        }

        string lowered = value.ToLowerInvariant();
        return ReservedWords.Contains(lowered)
            || IsIllegalInitial(value[0])
            || !HasOnlyLegalCharacters(value)
            || !string.Equals(lowered, value, StringComparison.Ordinal);
    }

    /// <summary>
    /// Ports <c>quote_identifier</c> (lines 8308-8320): refuses a name holding one of SQLAlchemy's placeholder tokens
    /// (<c>_check_reserved_token</c>, lines 279-295), then writes it between the quotes, escaped.
    /// </summary>
    /// <param name="value">The name.</param>
    /// <returns>The quoted name.</returns>
    /// <exception cref="SqlCompileException">The name holds <c>__[</c>, capitals and <c>_</c>.</exception>
    public virtual string QuoteIdentifier(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        string? token = FindReservedToken(value);
        if (token is not null)
        {
            throw new SqlCompileException(
                $"Identifier {PythonStringRepr.Repr(value)} contains {PythonStringRepr.Repr(token)}, which is reserved for SQLAlchemy placeholder tokens");
        }

        return InitialQuote + EscapeIdentifier(value) + FinalQuote;
    }

    /// <summary>Ports <c>_escape_identifier</c> (lines 8268-8278): the closing quote doubled, and <c>%</c> doubled for a percent parameter style.</summary>
    /// <param name="value">The name.</param>
    /// <returns>The escaped name.</returns>
    protected virtual string EscapeIdentifier(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        string escaped = value.Replace(FinalQuote, FinalQuote + FinalQuote, StringComparison.Ordinal);
        return doublePercents ? escaped.Replace("%", "%%", StringComparison.Ordinal) : escaped;
    }

    /// <summary><c>ILLEGAL_INITIAL_CHARACTERS</c> (line 258): the digits <c>0</c> to <c>9</c> and <c>$</c>.</summary>
    private static bool IsIllegalInitial(char first) => char.IsAsciiDigit(first) || first == '$';

    /// <summary>
    /// <c>LEGAL_CHARACTERS</c>, <c>re.compile(r"^[A-Z0-9_$]+$", re.I)</c> (line 256) as <c>re.match</c> applies it: one
    /// or more legal characters, and <c>$</c> also matches before a final newline.
    /// </summary>
    private static bool HasOnlyLegalCharacters(string value)
    {
        ReadOnlySpan<char> body = value.EndsWith('\n') ? value.AsSpan(0, value.Length - 1) : value;
        return !body.IsEmpty && !body.ContainsAnyExcept(LegalCharacters);
    }

    /// <summary>
    /// <c>_RESERVED_TOKEN</c>, <c>re.compile(r"__\[[A-Z]+_")</c> (line 279), searched as <c>re.search</c> does: the
    /// leftmost <c>__[</c> followed by capitals and <c>_</c>, the capitals taken greedily.
    /// </summary>
    private static string? FindReservedToken(string value)
    {
        for (int start = value.IndexOf("__[", StringComparison.Ordinal); start >= 0; start = value.IndexOf("__[", start + 1, StringComparison.Ordinal))
        {
            string? token = TokenAt(value, start);
            if (token is not null)
            {
                return token;
            }
        }

        return null;
    }

    /// <summary>The token starting at a <c>__[</c>: one or more capitals and then <c>_</c>, or <see langword="null"/>.</summary>
    private static string? TokenAt(string value, int start)
    {
        int end = start + 3;
        while (end < value.Length && char.IsAsciiLetterUpper(value[end]))
        {
            end++;
        }

        return end > start + 3 && end < value.Length && value[end] == '_' ? value[start..(end + 1)] : null;
    }
}

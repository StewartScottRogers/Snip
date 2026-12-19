using System.Text;

namespace Snip.Csvkit.Sql.Functions.Scalar.Printf;

/// <summary>
/// The text conversions (<c>printf.html</c>): <c>s</c> and <c>z</c> the text (NULL is empty); <c>q</c> the text with each
/// single quote doubled, <c>Q</c> that inside single quotes (NULL is <c>NULL</c>), <c>w</c> with each double quote doubled
/// (NULL is <c>(NULL)</c> for <c>q</c> and <c>w</c>); <c>c</c> the first character, repeated as many times as the
/// precision. The precision cuts the text before quoting, and the width counts bytes, or characters with the <c>!</c>
/// flag (observed, sqlite3 3.50.4: <c>%3s</c> of <c>é</c> pads with one space). SQLite can cut a character's UTF-8 bytes
/// apart; .NET text cannot hold a partial character, so it reads as U+FFFD.
/// </summary>
internal static class SqlPrintfTexts
{
    /// <summary><c>s</c> and <c>z</c>.</summary>
    internal static string Text(SqlPrintfSpecification specification, SqlPrintfArguments arguments)
    {
        string text = Cut(arguments.NextText() ?? string.Empty, specification);
        return SqlPrintfPadding.Pad(text, LengthOf(text, specification), specification);
    }

    /// <summary><c>q</c>, <c>Q</c> and <c>w</c>.</summary>
    internal static string Quoted(SqlPrintfSpecification specification, SqlPrintfArguments arguments)
    {
        string? text = arguments.NextText();
        string quoted = text is null ? NullText(specification.Conversion) : Quote(Cut(text, specification), specification.Conversion);
        return SqlPrintfPadding.Pad(quoted, LengthOf(quoted, specification), specification);
    }

    /// <summary><c>c</c>.</summary>
    internal static string Character(SqlPrintfSpecification specification, SqlPrintfArguments arguments)
    {
        string text = arguments.NextText() ?? string.Empty;
        string first = text.Length == 0 ? string.Empty : text.EnumerateRunes().First().ToString();
        int count = first.Length == 0 ? 0 : specification.Precision ?? 1;
        return SqlPrintfPadding.Pad(string.Concat(Enumerable.Repeat(first, count)), count, specification);
    }

    private static string NullText(char conversion) => conversion == 'Q' ? "NULL" : "(NULL)";

    private static string Quote(string text, char conversion)
    {
        string mark = conversion == 'w' ? "\"" : "'";
        string escaped = text.Replace(mark, mark + mark, StringComparison.Ordinal);
        return conversion == 'Q' ? "'" + escaped + "'" : escaped;
    }

    // The text cut to the precision: bytes, or characters with the ! flag.
    private static string Cut(string text, SqlPrintfSpecification specification)
    {
        if (specification.Precision is not int precision)
        {
            return text;
        }

        if (specification.AlternateForm2)
        {
            return SqlScalarArguments.Join(text.EnumerateRunes().Take(precision));
        }

        byte[] bytes = Encoding.UTF8.GetBytes(text);
        return bytes.Length <= precision ? text : Encoding.UTF8.GetString(bytes, 0, precision);
    }

    private static int LengthOf(string text, SqlPrintfSpecification specification) =>
        specification.AlternateForm2 ? text.EnumerateRunes().Count() : Encoding.UTF8.GetByteCount(text);
}

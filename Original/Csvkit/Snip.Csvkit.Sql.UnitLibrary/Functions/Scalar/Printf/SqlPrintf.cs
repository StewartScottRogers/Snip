using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Scalar.Printf;

/// <summary>
/// SQLite's <c>printf()</c> (<c>printf.html</c>): copies the format, replacing each <c>%</c> conversion
/// (<see cref="SqlPrintfSpecificationReader"/>) with an argument formatted by <see cref="SqlPrintfConversions"/>.
/// Observed, sqlite3 3.50.4: a <c>%</c> that ends the format is itself (<c>printf('abc%')</c> is <c>abc%</c>); an
/// unknown or unfinished conversion ends the output there (<c>printf('a%y')</c> is <c>a</c>); the result is NULL when
/// nothing was written and no conversion done (<c>printf('')</c>, <c>printf('%5')</c>) and when a width or an integer's
/// precision passes a billion bytes.
/// </summary>
internal static class SqlPrintf
{
    /// <summary>The formatted text, or NULL.</summary>
    internal static SqlValue Format(string format, SqlPrintfArguments arguments)
    {
        SqlPrintfOutput output = new();
        int index = 0;
        while (index < format.Length && !output.IsTooBig)
        {
            int percent = WriteTextBeforePercent(format, index, output);
            index = percent + 1;
            if (percent < 0 || !TryConvert(format, ref index, arguments, output))
            {
                break;
            }
        }

        return output.ToValue();
    }

    // Writes the text from index to the next %, and returns where that % is, or -1 when there is none.
    private static int WriteTextBeforePercent(string format, int index, SqlPrintfOutput output)
    {
        int percent = format.IndexOf('%', index);
        int textEnd = percent < 0 ? format.Length : percent;
        if (textEnd > index)
        {
            output.Append(format[index..textEnd]);
        }

        return percent;
    }

    // Writes the conversion after a % at index - 1; false when it is unknown or unfinished, which ends the output.
    private static bool TryConvert(string format, ref int index, SqlPrintfArguments arguments, SqlPrintfOutput output)
    {
        SqlPrintfSpecification? specification = index == format.Length
            ? SqlPrintfSpecification.LoneTrailingPercent
            : SqlPrintfSpecificationReader.Read(format, ref index, arguments);
        if (specification is not null)
        {
            output.Append(SqlPrintfConversions.Convert(specification, arguments));
        }

        return specification is not null;
    }
}

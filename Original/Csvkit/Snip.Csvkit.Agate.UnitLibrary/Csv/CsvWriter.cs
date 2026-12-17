using System.Text;

namespace Snip.Csvkit.Agate.Csv;

/// <summary>
/// CPython 3.14's <c>csv.writer</c>: writes records as <c>csv_writerow</c>, <c>join_append</c> and
/// <c>join_append_data</c> in <c>Modules/_csv.c</c> do. A field is a <see cref="string"/>,
/// <see langword="null"/> (None, written empty), or any other value, written as Python's <c>str()</c> of it.
/// </summary>
public sealed class CsvWriter
{
    private readonly TextWriter output;

    /// <summary>Creates a writer onto <paramref name="output"/>.</summary>
    /// <param name="output">Where each record goes, line terminator included.</param>
    /// <param name="dialect">The dialect.</param>
    public CsvWriter(TextWriter output, CsvDialect dialect)
    {
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(dialect);
        this.output = output;
        Dialect = dialect;
    }

    /// <summary>Gets the dialect.</summary>
    public CsvDialect Dialect { get; }

    /// <summary>Writes one record, as <c>writer.writerow(row)</c> does.</summary>
    /// <param name="row">The fields.</param>
    /// <exception cref="CsvException">The <c>_csv.Error</c> CPython raises for a field it cannot write in this dialect.</exception>
    public void WriteRow(IEnumerable<object?> row)
    {
        ArgumentNullException.ThrowIfNull(row);
        StringBuilder record = new();
        int fieldCount = 0;
        bool nullField = false;
        foreach (object? value in row)
        {
            nullField = value is null;
            AppendField(record, fieldCount, ToFieldText(value), IsQuotedByStyle(value));
            fieldCount++;
        }

        if (fieldCount > 0 && record.Length == 0)
        {
            RejectUnquotableEmptyRecord(nullField);
            AppendField(record, 0, null, quoted: true);
        }

        record.Append(Dialect.LineTerminator);
        output.Write(record.ToString());
    }

    /// <summary>Writes each record in turn, as <c>writer.writerows(rows)</c> does.</summary>
    /// <param name="rows">The records.</param>
    public void WriteRows(IEnumerable<IEnumerable<object?>> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        foreach (IEnumerable<object?> row in rows)
        {
            WriteRow(row);
        }
    }

    private static string? ToFieldText(object? value) => value is null or string ? (string?)value : PythonText.Str(value);

    private bool QuotesNone() => Dialect.Quoting is CsvQuoting.Strings or CsvQuoting.NotNull;

    private bool IsQuotedByStyle(object? value) => Dialect.Quoting switch
    {
        CsvQuoting.NonNumeric => !PythonText.IsNumber(value),
        CsvQuoting.All => true,
        CsvQuoting.Strings => value is string,
        CsvQuoting.NotNull => value is not null,
        _ => false,
    };

    private void RejectUnquotableEmptyRecord(bool nullField)
    {
        if (Dialect.Quoting == CsvQuoting.None || (nullField && QuotesNone()))
        {
            throw new CsvException("single empty field record must be quoted");
        }
    }

    private void AppendField(StringBuilder record, int fieldIndex, string? text, bool quoted)
    {
        quoted |= IsEmptyFieldAfterSpace(text);
        StringBuilder content = new();
        foreach (int codePoint in CodePoints.Of(text ?? string.Empty))
        {
            quoted |= AppendCodePoint(content, codePoint);
        }

        if (fieldIndex > 0)
        {
            CodePoints.Append(record, Dialect.Delimiter);
        }

        AppendQuoteIf(record, quoted);
        record.Append(content);
        AppendQuoteIf(record, quoted);
    }

    /// <summary>An empty field after a space delimiter with skipinitialspace must be quoted, or cannot be written.</summary>
    /// <returns>True when the field must be quoted.</returns>
    private bool IsEmptyFieldAfterSpace(string? text)
    {
        if (!string.IsNullOrEmpty(text) || !SkipsSpaceDelimiters())
        {
            return false;
        }

        if (Dialect.Quoting == CsvQuoting.None || (text is null && QuotesNone()))
        {
            throw new CsvException("empty field must be quoted if delimiter is a space and skipinitialspace is true");
        }

        return true;
    }

    private bool SkipsSpaceDelimiters() => Dialect.Delimiter == ' ' && Dialect.SkipInitialSpace;

    private void AppendQuoteIf(StringBuilder record, bool quoted)
    {
        if (quoted)
        {
            CodePoints.Append(record, Dialect.QuoteChar);
        }
    }

    private bool IsSpecial(int codePoint) =>
        IsDialectCharacter(codePoint) || codePoint is '\n' or '\r' || Dialect.LineTerminatorCodePoints.Contains(codePoint);

    private bool IsDialectCharacter(int codePoint) =>
        codePoint == Dialect.Delimiter || codePoint == Dialect.EscapeChar || codePoint == Dialect.QuoteChar;

    /// <summary>Appends one code point of a field, escaped or doubled as the dialect asks.</summary>
    /// <returns>True when the code point makes the field need quoting.</returns>
    private bool AppendCodePoint(StringBuilder content, int codePoint)
    {
        bool needsQuoting = false;
        if (IsSpecial(codePoint))
        {
            bool wantEscape = WantsEscape(content, codePoint);
            needsQuoting = Dialect.Quoting != CsvQuoting.None && !wantEscape;
            if (wantEscape)
            {
                AppendEscapeChar(content);
            }
        }

        CodePoints.Append(content, codePoint);
        return needsQuoting;
    }

    private bool WantsEscape(StringBuilder content, int codePoint)
    {
        if (Dialect.Quoting == CsvQuoting.None)
        {
            return true;
        }

        if (codePoint == Dialect.QuoteChar)
        {
            if (Dialect.DoubleQuote)
            {
                CodePoints.Append(content, Dialect.QuoteChar);
            }

            return !Dialect.DoubleQuote;
        }

        return codePoint == Dialect.EscapeChar;
    }

    private void AppendEscapeChar(StringBuilder content)
    {
        if (Dialect.EscapeChar == CsvDialect.NotSet)
        {
            throw new CsvException("need to escape, but no escapechar set");
        }

        CodePoints.Append(content, Dialect.EscapeChar);
    }
}

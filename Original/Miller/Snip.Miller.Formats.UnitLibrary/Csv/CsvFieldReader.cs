using System.Globalization;
using System.Text;
using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Csv;

/// <summary>
/// Splits CSV text into lines and lines into fields as Go's <c>encoding/csv</c> reader does, which mlr 6.24.0 reads CSV
/// with: a field in double quotes may hold the separator, line feeds and doubled quotes; a line ending in a carriage
/// return and line feed ends in a line feed alone. Miller's changes are kept: an empty line is one empty field, and a
/// parse error after at least one whole field ends the record there instead of failing.
/// </summary>
internal sealed class CsvFieldReader
{
    private const string BareQuote = "bare \" in non-quoted-field";
    private const string ExtraneousQuote = "extraneous or missing \" in quoted-field";

    private readonly TextReader input;
    private readonly char separator;
    private readonly bool lazyQuotes;
    private readonly bool trimLeadingSpace;
    private readonly StringBuilder lineText = new();
    private readonly StringBuilder value = new();
    private List<string> fields = [];
    private string current = string.Empty;
    private int at;
    private int column;
    private int lineNumber;
    private int positionLine;
    private int recordLine;

    /// <summary>Initializes a new instance of the <see cref="CsvFieldReader"/> class.</summary>
    /// <param name="input">The input text.</param>
    /// <param name="separator">The field separator.</param>
    /// <param name="options">The CSV options, of which it reads <see cref="CsvReaderOptions.LazyQuotes"/> and <see cref="CsvReaderOptions.TrimLeadingSpace"/>.</param>
    public CsvFieldReader(TextReader input, char separator, CsvReaderOptions options)
    {
        this.input = input;
        this.separator = separator;
        this.lazyQuotes = options.LazyQuotes;
        this.trimLeadingSpace = options.TrimLeadingSpace;
    }

    /// <summary>Gets the most characters a line or a field may hold.</summary>
    public int LongestText { get; init; } = RecordTextLimit.LongestText;

    /// <summary>Reads the next line with its line feed, if it has one; a carriage return before the line feed, or at the very end, is dropped, and a byte order mark at the start of the input is removed. An input that fails as it is read, as damaged compressed data does, ends there.</summary>
    /// <returns>The line, or <see langword="null"/> at the end of the input.</returns>
    /// <exception cref="MillerFormatException">The line is too long.</exception>
    public string? ReadLine()
    {
        StringBuilder text = this.lineText.Clear();
        int next;
        while ((next = this.ReadCharacter()) != -1)
        {
            RecordTextLimit.CheckRoom(text, 1, this.LongestText).Append((char)next);
            if (next == '\n')
            {
                break;
            }
        }

        if (text.Length == 0)
        {
            return null;
        }

        this.lineNumber++;
        DropCarriageReturn(text);
        string line = text.ToString();
        return this.lineNumber == 1 ? CsvFormat.WithoutByteOrderMark(line) : line;
    }

    /// <summary>Splits one record into fields, starting from its first line and reading more lines while a quoted field spans them.</summary>
    /// <param name="firstLine">The record's first line, from <see cref="ReadLine"/>.</param>
    /// <returns>The fields; after a parse error, the whole fields before it.</returns>
    /// <exception cref="MillerFormatException">A parse error came before the first whole field.</exception>
    public List<string> ParseRecord(string firstLine)
    {
        this.fields = [];
        this.current = firstLine;
        this.at = 0;
        this.column = 1;
        this.recordLine = this.lineNumber;
        this.positionLine = this.lineNumber;
        string? error = this.ParseFields();
        return error is not null && this.fields.Count == 0 ? throw new MillerFormatException("mlr: " + error) : this.fields;
    }

    /// <summary>Reads a character, or gives -1 at the end. mlr writes records without end after an input that failed; snip ends (KnownDifferences.txt).</summary>
    private int ReadCharacter()
    {
        try
        {
            return this.input.Read();
        }
        catch (IOException)
        {
            return -1;
        }
    }

    private static void DropCarriageReturn(StringBuilder text)
    {
        int length = text.Length;
        if (text[length - 1] == '\r')
        {
            text.Length = length - 1;
        }
        else if (length >= 2 && text[length - 1] == '\n' && text[length - 2] == '\r')
        {
            text.Remove(length - 2, 1);
        }
    }

    /// <summary>Parses fields until the record ends; returns the parse error, or <see langword="null"/>.</summary>
    private string? ParseFields()
    {
        string? error = null;
        bool more = true;
        while (more && error is null)
        {
            this.SkipLeadingSpace();
            more = this.at < this.current.Length && this.current[this.at] == '"'
                ? this.ParseQuotedField(out error)
                : this.ParseBareField(out error);
        }

        return error;
    }

    /// <summary>Under <c>--csv-trim-leading-space</c>, moves past the white space a field starts with, up to the line feed that ends the line; an error's column counts what was skipped.</summary>
    private void SkipLeadingSpace()
    {
        if (!this.trimLeadingSpace)
        {
            return;
        }

        int start = this.at;
        while (this.at < this.current.Length && this.current[this.at] != '\n' && char.IsWhiteSpace(this.current[this.at]))
        {
            this.at++;
        }

        this.column += this.ByteCount(start, this.at);
    }

    private bool ParseBareField(out string? error)
    {
        int comma = this.current.IndexOf(this.separator, this.at);
        int end = comma >= 0 ? comma : this.current.Length - (this.current.EndsWith('\n') ? 1 : 0);
        int quote = this.lazyQuotes ? -1 : this.current.IndexOf('"', this.at, end - this.at);
        if (quote >= 0)
        {
            error = this.Error(this.column + this.ByteCount(this.at, quote), BareQuote);
            return false;
        }

        error = null;
        this.fields.Add(this.current[this.at..end]);
        if (comma < 0)
        {
            return false;
        }

        this.column += this.ByteCount(this.at, comma + 1);
        this.at = comma + 1;
        return true;
    }

    private bool ParseQuotedField(out string? error)
    {
        this.value.Clear();
        this.at++;
        this.column++;
        error = null;
        bool? more = null;
        while (more is null)
        {
            int quote = this.current.IndexOf('"', this.at);
            if (quote >= 0)
            {
                this.value.Append(this.current, this.at, quote - this.at);
                this.column += this.ByteCount(this.at, quote + 1);
                this.at = quote + 1;
                more = this.AfterClosingQuote(out error);
            }
            else
            {
                more = this.AtEndOfLine(out error);
            }
        }

        return more.Value;
    }

    /// <summary>Reads what follows a quote inside a quoted field: <see langword="null"/> while the field goes on.</summary>
    private bool? AfterClosingQuote(out string? error)
    {
        error = null;
        string rest = this.current[this.at..];
        if (rest.StartsWith('"'))
        {
            this.value.Append('"');
            this.at++;
            this.column++;
            return null;
        }

        if (rest.StartsWith(this.separator))
        {
            this.column += this.ByteCount(this.at, this.at + 1);
            this.at++;
            this.fields.Add(this.value.ToString());
            return true;
        }

        if (rest.Length == 0 || rest == "\n")
        {
            this.fields.Add(this.value.ToString());
            return false;
        }

        if (this.lazyQuotes)
        {
            this.value.Append('"');
            return null;
        }

        error = this.Error(this.column - 1, ExtraneousQuote);
        return false;
    }

    /// <summary>Takes the rest of the line into a quoted field and reads the next line: <see langword="null"/> while the field goes on.</summary>
    private bool? AtEndOfLine(out string? error)
    {
        error = null;
        if (this.at < this.current.Length)
        {
            RecordTextLimit.CheckRoom(this.value, this.current.Length - this.at, this.LongestText).Append(this.current, this.at, this.current.Length - this.at);
            this.column += this.ByteCount(this.at, this.current.Length);
            this.current = this.ReadLine() ?? string.Empty;
            this.at = 0;
            this.positionLine = this.lineNumber;
            this.column = this.current.Length > 0 ? 1 : this.column;
            return null;
        }

        if (!this.lazyQuotes)
        {
            error = this.Error(this.column, ExtraneousQuote);
            return false;
        }

        this.fields.Add(this.value.ToString());
        return false;
    }

    private int ByteCount(int from, int to) => MillerTextEncoding.Instance.GetByteCount(this.current.AsSpan(from, to - from));

    private string Error(int errorColumn, string what)
    {
        string where = string.Format(CultureInfo.InvariantCulture, "parse error on line {0}, column {1}: {2}", this.positionLine, errorColumn, what);
        return this.recordLine == this.positionLine
            ? where
            : string.Format(CultureInfo.InvariantCulture, "record on line {0}; {1}", this.recordLine, where);
    }
}

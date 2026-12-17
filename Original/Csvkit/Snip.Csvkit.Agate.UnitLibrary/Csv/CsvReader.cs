using System.Globalization;
using System.Text;

namespace Snip.Csvkit.Agate.Csv;

/// <summary>
/// CPython 3.14's <c>csv.reader</c>: reads records from lines as the state machine in
/// <c>Modules/_csv.c</c> (<c>parse_process_char</c>, <c>Reader_iternext</c>) does. A field is a
/// <see cref="string"/>, or under <see cref="CsvQuoting.NonNumeric"/>, <see cref="CsvQuoting.Strings"/> and
/// <see cref="CsvQuoting.NotNull"/> a <see cref="double"/> or <see langword="null"/> (None).
/// </summary>
public sealed class CsvReader
{
    /// <summary>CPython's default field size limit, <c>128 * 1024</c> characters.</summary>
    public const long DefaultFieldSizeLimit = 128 * 1024;

    private const int EndOfLine = -2;

    private readonly IEnumerator<string> lines;
    private readonly long fieldSizeLimit;
    private readonly StringBuilder field = new();
    private readonly Action<int>[] handlers;
    private List<object?> fields = [];
    private long fieldLength;
    private ParserState state;
    private bool unquotedField;

    /// <summary>Creates a reader over <paramref name="lines"/>.</summary>
    /// <param name="lines">
    /// The input lines, each with its line ending, as a file opened with <c>newline=''</c> gives them
    /// (<see cref="PythonTextLines.SplitKeepingLineEnds"/>).
    /// </param>
    /// <param name="dialect">The dialect.</param>
    /// <param name="fieldSizeLimit">The most characters a field may hold (<c>csv.field_size_limit</c>).</param>
    public CsvReader(IEnumerable<string> lines, CsvDialect dialect, long fieldSizeLimit = DefaultFieldSizeLimit)
    {
        ArgumentNullException.ThrowIfNull(lines);
        ArgumentNullException.ThrowIfNull(dialect);
        this.lines = lines.GetEnumerator();
        Dialect = dialect;
        this.fieldSizeLimit = fieldSizeLimit;
        handlers =
        [
            StartRecord,
            StartField,
            EscapedChar,
            InField,
            InQuotedField,
            EscapeInQuotedField,
            QuoteInQuotedField,
            EatCarriageReturnOrNewline,
            AfterEscapedCarriageReturnOrNewline,
        ];
    }

    private enum ParserState
    {
        StartRecord,
        StartField,
        EscapedChar,
        InField,
        InQuotedField,
        EscapeInQuotedField,
        QuoteInQuotedField,
        EatCarriageReturnOrNewline,
        AfterEscapedCarriageReturnOrNewline,
    }

    /// <summary>Gets the dialect.</summary>
    public CsvDialect Dialect { get; }

    /// <summary>Gets the number of lines read so far (<c>line_num</c>).</summary>
    public long LineNumber { get; private set; }

    /// <summary>Reads the next record, as <c>next(reader)</c> does.</summary>
    /// <returns>The record's fields (an empty list for a blank line), or <see langword="null"/> at the end of the input.</returns>
    /// <exception cref="CsvException">The <c>_csv.Error</c> CPython raises for bad CSV or a field over the limit.</exception>
    /// <exception cref="PythonException">The <c>ValueError</c> of an unquoted field that is not a float under a float-reading quoting style.</exception>
    public IReadOnlyList<object?>? ReadRow()
    {
        fields = [];
        field.Clear();
        fieldLength = 0;
        state = ParserState.StartRecord;
        unquotedField = false;
        do
        {
            if (!lines.MoveNext())
            {
                return FinishAtEndOfInput();
            }

            LineNumber++;
            foreach (int codePoint in CodePoints.Of(lines.Current))
            {
                ProcessCodePoint(codePoint);
            }

            ProcessCodePoint(EndOfLine);
        }
        while (state != ParserState.StartRecord);

        return fields;
    }

    private static bool IsLineEnd(int codePoint) => codePoint is '\n' or '\r' or EndOfLine;

    private List<object?>? FinishAtEndOfInput()
    {
        if (fieldLength == 0 && state != ParserState.InQuotedField)
        {
            return null;
        }

        if (Dialect.Strict)
        {
            throw new CsvException("unexpected end of data");
        }

        SaveField();
        return fields;
    }

    private bool IsQuote(int codePoint) => codePoint == Dialect.QuoteChar && Dialect.Quoting != CsvQuoting.None;

    private ParserState StateAfterLineEnd(int codePoint) =>
        codePoint == EndOfLine ? ParserState.StartRecord : ParserState.EatCarriageReturnOrNewline;

    private void ProcessCodePoint(int codePoint) => handlers[(int)state](codePoint);

    private void StartRecord(int codePoint)
    {
        if (codePoint == EndOfLine)
        {
            return;
        }

        if (codePoint is '\n' or '\r')
        {
            state = ParserState.EatCarriageReturnOrNewline;
            return;
        }

        state = ParserState.StartField;
        StartField(codePoint);
    }

    private void StartField(int codePoint)
    {
        unquotedField = true;
        if (IsLineEnd(codePoint))
        {
            EndRecord(codePoint);
        }
        else if (IsQuote(codePoint))
        {
            unquotedField = false;
            state = ParserState.InQuotedField;
        }
        else
        {
            StartUnquotedField(codePoint);
        }
    }

    private void StartUnquotedField(int codePoint)
    {
        if (codePoint == Dialect.EscapeChar)
        {
            state = ParserState.EscapedChar;
        }
        else if (IsSkippedSpace(codePoint))
        {
            // CPython ignores spaces at the start of a field.
        }
        else if (codePoint == Dialect.Delimiter)
        {
            SaveField();
        }
        else
        {
            AddCodePoint(codePoint);
            state = ParserState.InField;
        }
    }

    private bool IsSkippedSpace(int codePoint) => codePoint == ' ' && Dialect.SkipInitialSpace;

    private void EndRecord(int codePoint)
    {
        SaveField();
        state = StateAfterLineEnd(codePoint);
    }

    private void EscapedChar(int codePoint)
    {
        if (codePoint is '\n' or '\r')
        {
            AddCodePoint(codePoint);
            state = ParserState.AfterEscapedCarriageReturnOrNewline;
            return;
        }

        AddCodePoint(codePoint == EndOfLine ? '\n' : codePoint);
        state = ParserState.InField;
    }

    private void AfterEscapedCarriageReturnOrNewline(int codePoint)
    {
        if (codePoint != EndOfLine)
        {
            InField(codePoint);
        }
    }

    private void InField(int codePoint)
    {
        if (IsLineEnd(codePoint))
        {
            EndRecord(codePoint);
        }
        else if (codePoint == Dialect.EscapeChar)
        {
            state = ParserState.EscapedChar;
        }
        else if (codePoint == Dialect.Delimiter)
        {
            SaveField();
            state = ParserState.StartField;
        }
        else
        {
            AddCodePoint(codePoint);
        }
    }

    private void InQuotedField(int codePoint)
    {
        if (codePoint == EndOfLine)
        {
            return;
        }

        if (codePoint == Dialect.EscapeChar)
        {
            state = ParserState.EscapeInQuotedField;
        }
        else if (IsQuote(codePoint))
        {
            state = Dialect.DoubleQuote ? ParserState.QuoteInQuotedField : ParserState.InField;
        }
        else
        {
            AddCodePoint(codePoint);
        }
    }

    private void EscapeInQuotedField(int codePoint)
    {
        AddCodePoint(codePoint == EndOfLine ? '\n' : codePoint);
        state = ParserState.InQuotedField;
    }

    private void QuoteInQuotedField(int codePoint)
    {
        if (IsQuote(codePoint))
        {
            AddCodePoint(codePoint);
            state = ParserState.InQuotedField;
        }
        else if (codePoint == Dialect.Delimiter)
        {
            SaveField();
            state = ParserState.StartField;
        }
        else if (IsLineEnd(codePoint))
        {
            EndRecord(codePoint);
        }
        else if (!Dialect.Strict)
        {
            AddCodePoint(codePoint);
            state = ParserState.InField;
        }
        else
        {
            throw new CsvException($"'{CodePoints.ToText(Dialect.Delimiter)}' expected after '{CodePoints.ToText(Dialect.QuoteChar)}'");
        }
    }

    private void EatCarriageReturnOrNewline(int codePoint)
    {
        if (codePoint == EndOfLine)
        {
            state = ParserState.StartRecord;
        }
        else if (codePoint is not ('\n' or '\r'))
        {
            throw new CsvException("new-line character seen in unquoted field - do you need to open the file with newline=''?");
        }
    }

    private void AddCodePoint(int codePoint)
    {
        if (fieldLength >= fieldSizeLimit)
        {
            throw new CsvException(string.Create(CultureInfo.InvariantCulture, $"field larger than field limit ({fieldSizeLimit})"));
        }

        CodePoints.Append(field, codePoint);
        fieldLength++;
    }

    private void SaveField()
    {
        if (unquotedField && fieldLength == 0 && ReadsEmptyUnquotedAsNone())
        {
            fields.Add(null);
            return;
        }

        string text = field.ToString();
        field.Clear();
        fieldLength = 0;
        fields.Add(ConvertField(text));
    }

    private bool ReadsEmptyUnquotedAsNone() => Dialect.Quoting is CsvQuoting.NotNull or CsvQuoting.Strings;

    private bool ReadsUnquotedAsFloat() => Dialect.Quoting is CsvQuoting.NonNumeric or CsvQuoting.Strings;

    private object ConvertField(string text) =>
        unquotedField && text.Length != 0 && ReadsUnquotedAsFloat() ? PythonFloat.Parse(text) : text;
}

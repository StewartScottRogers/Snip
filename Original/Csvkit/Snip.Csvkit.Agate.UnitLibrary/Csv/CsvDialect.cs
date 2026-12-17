namespace Snip.Csvkit.Agate.Csv;

/// <summary>
/// A validated CSV dialect, as CPython 3.14's <c>_csv.Dialect</c> builds one from keyword arguments
/// (<c>dialect_new</c> in <c>Modules/_csv.c</c>). Characters are Unicode code points;
/// <see cref="NotSet"/> marks an escape or quote character that is None.
/// </summary>
public sealed class CsvDialect
{
    /// <summary>The code point value CPython uses for a character that is None (<c>NOT_SET</c>).</summary>
    public const int NotSet = -1;

    private CsvDialect(int delimiter, int quoteChar, int escapeChar, string lineTerminator)
    {
        Delimiter = delimiter;
        QuoteChar = quoteChar;
        EscapeChar = escapeChar;
        LineTerminator = lineTerminator;
        LineTerminatorCodePoints = CodePoints.Of(lineTerminator);
    }

    /// <summary>Gets the delimiter's code point.</summary>
    public int Delimiter { get; }

    /// <summary>Gets the quote character's code point, or <see cref="NotSet"/>.</summary>
    public int QuoteChar { get; }

    /// <summary>Gets the escape character's code point, or <see cref="NotSet"/>.</summary>
    public int EscapeChar { get; }

    /// <summary>Gets the text the writer ends each record with.</summary>
    public string LineTerminator { get; }

    /// <summary>Gets the quoting style.</summary>
    public CsvQuoting Quoting { get; private init; }

    /// <summary>Gets a value indicating whether a quote character in a quoted field is written and read doubled.</summary>
    public bool DoubleQuote { get; private init; }

    /// <summary>Gets a value indicating whether spaces after a delimiter are skipped.</summary>
    public bool SkipInitialSpace { get; private init; }

    /// <summary>Gets a value indicating whether bad CSV raises an error.</summary>
    public bool Strict { get; private init; }

    /// <summary>Gets the line terminator's code points.</summary>
    internal IReadOnlyList<int> LineTerminatorCodePoints { get; }

    /// <summary>
    /// Builds and validates a dialect from <paramref name="options"/>, raising the error CPython's
    /// <c>dialect_new</c> raises for a bad one.
    /// </summary>
    /// <param name="options">The keyword arguments; a <see langword="null"/> one takes CPython's default.</param>
    /// <returns>The dialect.</returns>
    /// <exception cref="PythonException">A <c>TypeError</c> or <c>ValueError</c>, worded as CPython words it.</exception>
    public static CsvDialect Create(CsvDialectOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        int delimiter = ReadCharacter("delimiter", options.Delimiter, ',', "a unicode character");
        int escapeChar = ReadCharacter("escapechar", options.EscapeChar, NotSet, "a unicode character or None");
        string? quoteChar = options.NoQuoteChar ? null : options.QuoteChar;
        int quote = ReadCharacter("quotechar", quoteChar, options.NoQuoteChar ? NotSet : '"', "a unicode character or None");
        CsvDialect dialect = new(delimiter, quote, escapeChar, options.LineTerminator ?? "\r\n")
        {
            Quoting = ReadQuoting(options),
            DoubleQuote = options.DoubleQuote ?? true,
            SkipInitialSpace = options.SkipInitialSpace ?? false,
            Strict = options.Strict ?? false,
        };
        dialect.Validate();
        return dialect;
    }

    private static CsvQuoting ReadQuoting(CsvDialectOptions options)
    {
        CsvQuoting quoting = options.Quoting ?? CsvQuoting.Minimal;
        if (quoting is < CsvQuoting.Minimal or > CsvQuoting.NotNull)
        {
            throw new PythonException("TypeError", "bad \"quoting\" value");
        }

        return options.NoQuoteChar && options.Quoting is null ? CsvQuoting.None : quoting;
    }

    private static int ReadCharacter(string name, string? value, int defaultValue, string expected)
    {
        if (value is null)
        {
            return defaultValue;
        }

        List<int> codePoints = CodePoints.Of(value);
        if (codePoints.Count != 1)
        {
            throw new PythonException("TypeError", $"\"{name}\" must be {expected}, not a string of length {codePoints.Count}");
        }

        return codePoints[0];
    }

    private void Validate()
    {
        if (Quoting != CsvQuoting.None && QuoteChar == NotSet)
        {
            throw new PythonException("TypeError", "quotechar must be set if quoting enabled");
        }

        CheckCharacter("delimiter", Delimiter, allowSpace: true);
        CheckCharacter("escapechar", EscapeChar, !SkipInitialSpace);
        CheckCharacter("quotechar", QuoteChar, !SkipInitialSpace);
        CheckDistinct("delimiter", "escapechar", Delimiter, EscapeChar);
        CheckDistinct("delimiter", "quotechar", Delimiter, QuoteChar);
        CheckDistinct("escapechar", "quotechar", EscapeChar, QuoteChar);
    }

    private void CheckCharacter(string name, int character, bool allowSpace)
    {
        if (IsLineBreakOrForbiddenSpace(character, allowSpace))
        {
            throw new PythonException("ValueError", $"bad {name} value");
        }

        if (LineTerminatorCodePoints.Contains(character))
        {
            throw new PythonException("ValueError", $"bad {name} or lineterminator value");
        }
    }

    private static bool IsLineBreakOrForbiddenSpace(int character, bool allowSpace) =>
        character is '\r' or '\n' || (character == ' ' && !allowSpace);

    private static void CheckDistinct(string firstName, string secondName, int first, int second)
    {
        if (first == second && first != NotSet)
        {
            throw new PythonException("ValueError", $"bad {firstName} or {secondName} value");
        }
    }
}

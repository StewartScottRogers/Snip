using System.Collections;
using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Arguments.Parsing;

namespace Snip.Csvkit.Arguments.Common;

/// <summary>
/// A csvkit tool's parsed <c>self.args</c> and what csvkit 2.2.0's <c>CSVKitUtility</c> (<c>csvkit/cli.py</c>)
/// reads from it: the reader and writer keyword arguments, the column offset, <c>-K</c> line skipping,
/// <c>--add-bom</c> and <c>additional_input_expected</c>.
/// </summary>
/// <param name="values">The values the tool's parser returned.</param>
public sealed class CommonArguments(ArgumentValues values)
{
    private static readonly byte[] Utf8ByteOrderMark = [0xEF, 0xBB, 0xBF];

    /// <summary>Gets the parsed values.</summary>
    public ArgumentValues Values { get; } = values ?? throw new ArgumentNullException(nameof(values));

    /// <summary>Python's truth value of a parsed value: <see langword="null"/>, <see langword="false"/>, zero, an empty string and an empty list are false.</summary>
    /// <param name="value">The value.</param>
    /// <returns>Whether Python treats it as true.</returns>
    public static bool IsTrue(object? value) => value switch
    {
        null => false,
        bool flag => flag,
        string text => text.Length > 0,
        BigInteger number => !number.IsZero,
        ICollection items => items.Count > 0,
        _ => true,
    };

    /// <summary><c>self.args.&lt;name&gt;</c>: the value, or Python's <c>AttributeError</c> when the parser has no such destination.</summary>
    /// <param name="name">The destination.</param>
    /// <returns>The value.</returns>
    /// <exception cref="PythonException"><c>AttributeError: 'Namespace' object has no attribute '&lt;name&gt;'</c>.</exception>
    public object? GetAttribute(string name) => Values.Contains(name)
        ? Values[name]
        : throw new PythonException("AttributeError", $"'Namespace' object has no attribute '{name}'");

    /// <summary><c>getattr(self.args, '&lt;name&gt;', None)</c>: the value, or <see langword="null"/> when the parser has no such destination.</summary>
    /// <param name="name">The destination.</param>
    /// <returns>The value, or <see langword="null"/>.</returns>
    public object? GetAttributeOrNone(string name) => Values.Contains(name) ? Values[name] : null;

    /// <summary>
    /// <c>_extract_csv_reader_kwargs</c> (cli.py lines 296-319): <c>-t</c> sets a tab delimiter over
    /// <c>-d</c>, an empty <c>-d</c> is dropped, and <c>header</c> is given as <see langword="false"/> only after <c>-H</c>.
    /// </summary>
    /// <returns>The reader's arguments.</returns>
    /// <exception cref="PythonException">A common option the reader reads was overridden (<c>AttributeError</c>), or <c>-z</c> does not fit a C long (<c>OverflowError</c>).</exception>
    public CsvReaderArguments ExtractCsvReaderArguments()
    {
        long? fieldSizeLimit = GetAttribute("field_size_limit") is BigInteger limit ? ToCLong(limit) : null;
        string? delimiter = IsTrue(GetAttribute("tabs")) ? "\t" : GetAttribute("delimiter") as string;
        CsvDialectOptions options = new()
        {
            Delimiter = string.IsNullOrEmpty(delimiter) ? null : delimiter,
            QuoteChar = GetAttribute("quotechar") as string,
            Quoting = GetAttribute("quoting") is BigInteger quoting ? (CsvQuoting)(int)quoting : null,
            DoubleQuote = GetAttribute("doublequote") as bool?,
            EscapeChar = GetAttribute("escapechar") as string,
            SkipInitialSpace = GetAttribute("skipinitialspace") as bool?,
        };
        return new CsvReaderArguments(options, fieldSizeLimit, IsTrue(GetAttributeOrNone("no_header_row")) ? false : null);
    }

    /// <summary><c>_extract_csv_writer_kwargs</c> (cli.py lines 321-330): whether <c>-l</c>/<c>--linenumbers</c> asks the writer for <c>line_numbers</c>.</summary>
    /// <returns><see langword="true"/> when the writer puts a line number column first.</returns>
    public bool ExtractCsvWriterLineNumbers() => IsTrue(GetAttributeOrNone("line_numbers"));

    /// <summary><c>get_column_offset</c> (cli.py lines 391-394): 0 with <c>--zero</c>, else 1.</summary>
    /// <returns>The offset of the first column's number.</returns>
    public int GetColumnOffset() => IsTrue(GetAttribute("zero_based")) ? 0 : 1;

    /// <summary>
    /// <c>skip_lines</c> (cli.py lines 396-404): the input after the first <c>-K</c> lines. A count of zero or
    /// less skips nothing; lines past the end are skipped as empty reads.
    /// </summary>
    /// <param name="lines">The input lines, each with its line ending.</param>
    /// <returns>The lines after the skipped ones.</returns>
    /// <exception cref="PythonException"><c>-K</c> was overridden (<c>AttributeError</c>), or its value is not an integer (<c>ValueError</c>).</exception>
    public IEnumerable<string> SkipLines(IEnumerable<string> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);
        return GetAttribute("skip_lines") is BigInteger count
            ? SkipCount(lines, count)
            : throw new PythonException("ValueError", "skip_lines argument must be an int");
    }

    /// <summary><c>run</c>'s <c>--add-bom</c> (cli.py lines 138-139): writes the UTF-8 byte-order mark to <paramref name="output"/> when asked.</summary>
    /// <param name="output">Standard output's bytes.</param>
    public void WriteByteOrderMarkWhenAsked(Stream output)
    {
        ArgumentNullException.ThrowIfNull(output);
        if (IsTrue(GetAttributeOrNone("add_bom")))
        {
            output.Write(Utf8ByteOrderMark);
        }
    }

    /// <summary><c>additional_input_expected</c> (cli.py lines 453-454): standard input is a terminal and no <c>FILE</c> was given.</summary>
    /// <param name="standardInputIsTerminal">Whether standard input is a terminal.</param>
    /// <returns>Whether the tool would wait for typed input.</returns>
    public bool AdditionalInputExpected(bool standardInputIsTerminal) =>
        standardInputIsTerminal && !IsTrue(GetAttribute("input_path"));

    private static long ToCLong(BigInteger limit) =>
        limit >= long.MinValue && limit <= long.MaxValue
            ? (long)limit
            : throw new PythonException("OverflowError", "Python int too large to convert to C long");

    private static IEnumerable<string> SkipCount(IEnumerable<string> lines, BigInteger count)
    {
        BigInteger skipped = BigInteger.Zero;
        foreach (string line in lines)
        {
            if (skipped < count)
            {
                skipped++;
                continue;
            }

            yield return line;
        }
    }
}

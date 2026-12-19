using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Table;

namespace Snip.Csvkit.Arguments.Common;

/// <summary>
/// What csvkit 2.2.0's <c>_extract_csv_reader_kwargs</c> (<c>csvkit/cli.py</c> lines 296-319) takes from the
/// common options: the reader's dialect keyword arguments, the <c>csv.field_size_limit</c> it sets, and
/// <c>header</c>, given only as <see langword="false"/> after <c>-H</c>.
/// </summary>
/// <param name="Options">The dialect keyword arguments (<c>delimiter</c>, <c>quotechar</c>, <c>quoting</c>, <c>doublequote</c>, <c>escapechar</c>, <c>skipinitialspace</c>).</param>
/// <param name="FieldSizeLimit">The <c>-z</c> field size limit, or <see langword="null"/> when not given.</param>
/// <param name="Header">The <c>header</c> keyword argument: <see langword="false"/> after <c>-H</c>, else <see langword="null"/> (not given).</param>
public sealed record CsvReaderArguments(CsvDialectOptions Options, long? FieldSizeLimit, bool? Header)
{
    /// <summary>Creates agate's reader over <paramref name="lines"/> with these arguments, as <c>agate.csv.reader(f, **kwargs)</c> does.</summary>
    /// <param name="lines">The input lines, each with its line ending.</param>
    /// <param name="lineNumbers">The <c>line_numbers</c> keyword argument a tool adds.</param>
    /// <returns>The reader.</returns>
    public AgateCsvReader CreateReader(IEnumerable<string> lines, bool lineNumbers = false) =>
        new(lines, Options, FieldSizeLimit, lineNumbers, Header ?? true);

    /// <summary>These arguments as <c>Table.from_csv</c>'s keyword arguments: the dialect, the field size limit and <c>header</c>.</summary>
    /// <returns>The options, with agate's defaults for the rest.</returns>
    public AgateCsvTableOptions ToTableOptions() => new(Options) { FieldSizeLimit = FieldSizeLimit, Header = Header ?? true };
}

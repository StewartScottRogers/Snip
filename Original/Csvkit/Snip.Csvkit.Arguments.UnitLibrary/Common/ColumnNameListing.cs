using System.Globalization;
using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Arguments.Common;

/// <summary>
/// csvkit 2.2.0's <c>print_column_names</c> (<c>csvkit/cli.py</c> lines 435-451), the <c>-n</c>/<c>--names</c>
/// listing: one <c>'%3i: %s'</c> line per column, numbered from 1, or from 0 with <c>--zero</c>.
/// </summary>
public static class ColumnNameListing
{
    /// <summary>Writes the listing of the header row after the <c>-K</c> lines.</summary>
    /// <param name="arguments">The tool's parsed arguments.</param>
    /// <param name="readerArguments">The tool's reader arguments (<see cref="CommonArguments.ExtractCsvReaderArguments"/>).</param>
    /// <param name="lines">The input lines, each with its line ending.</param>
    /// <param name="output">Standard output.</param>
    /// <exception cref="RequiredHeaderException"><c>-H</c>/<c>--no-header-row</c> was given.</exception>
    /// <exception cref="PythonException">The input has no rows (<c>StopIteration</c>).</exception>
    public static void Print(CommonArguments arguments, CsvReaderArguments readerArguments, IEnumerable<string> lines, TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(readerArguments);
        ArgumentNullException.ThrowIfNull(output);
        if (CommonArguments.IsTrue(arguments.GetAttributeOrNone("no_header_row")))
        {
            throw new RequiredHeaderException("You cannot use --no-header-row with the -n or --names options.");
        }

        int start = CommonArguments.IsTrue(arguments.GetAttributeOrNone("zero_based")) ? 0 : 1;
        IReadOnlyList<object?> header = readerArguments.CreateReader(arguments.SkipLines(lines)).ReadRow()
            ?? throw new PythonException("StopIteration", string.Empty);
        ColumnNames names = new(header, isTuple: false);
        for (int index = 0; index < names.Count; index++)
        {
            output.Write($"{(start + index).ToString(CultureInfo.InvariantCulture),3}: {names.StrAt(index)}\n");
        }
    }
}

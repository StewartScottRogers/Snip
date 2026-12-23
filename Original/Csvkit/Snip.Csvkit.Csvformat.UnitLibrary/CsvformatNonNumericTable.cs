using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Arguments.Common;
using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit.Csvformat;

/// <summary>
/// The <c>--out-quoting 2</c> (<c>QUOTE_NONNUMERIC</c>) branch of csvformat's <c>main</c> (csvkit 2.2.0,
/// <c>csvkit/utilities/csvformat.py</c>): the whole input is read through agate's <c>Table.from_csv</c>, each column
/// inferred as <c>Number</c> or <c>Text</c>, so the writer leaves numbers unquoted and quotes everything else.
/// </summary>
internal static class CsvformatNonNumericTable
{
    /// <summary>Reads the input into a table, then writes its column names unless <c>-E</c>, and its rows.</summary>
    /// <param name="values">The parsed arguments.</param>
    /// <param name="readerArguments">The reader's keyword arguments (<c>self.reader_kwargs</c>).</param>
    /// <param name="inputFile">The input.</param>
    /// <param name="writer">The output's writer.</param>
    /// <param name="standardError">Where agate's warnings go.</param>
    /// <exception cref="PythonException">What reading the input or building the table raises; nothing is written then.</exception>
    internal static void Write(CommonArguments values, CsvReaderArguments readerArguments, CsvkitInputFile inputFile, AgateCsvWriter writer, TextWriter standardError)
    {
        // from_csv's sniff_limit defaults to 0, which does not sniff; null would sniff the whole input.
        AgateCsvTableOptions options = readerArguments.ToTableOptions() with
        {
            SkipLines = (BigInteger)values.GetAttribute("skip_lines")!,
            SniffLimit = BigInteger.Zero,
        };
        AgateTypeTester tester = CsvkitColumnTypes.Get(new CsvkitTypeArguments(
            Locale: (string)values.GetAttribute("locale")!,
            OutQuoting: CsvformatArguments.NonNumericQuoting));
        AgateWarnings warnings = new(standardError, CommonArguments.IsTrue(values.GetAttribute("no_header_row")));
        AgateTable table = AgateCsvTableReader.Read(new AgateCsvInput(inputFile.IsStandardInput, () => [.. inputFile.Lines]), options, tester, warnings);
        if (!CommonArguments.IsTrue(values.GetAttribute("skip_header")))
        {
            writer.WriteRow(table.ColumnNames);
        }

        writer.WriteRows(table.Rows);
    }
}

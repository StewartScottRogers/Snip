using System.Globalization;

namespace Snip.Ripgrep.Printer.Standard;

/// <summary>Writes ripgrep's summary output for one file: <c>-c</c>, <c>--count-matches</c>, <c>-l</c> and <c>--files-without-match</c>, each path in its colour and hyperlink.</summary>
/// <param name="output">The output written to; summary output does not count as bytes printed in <c>--stats</c>.</param>
/// <param name="options">The printer options.</param>
internal sealed class SummaryWriter(PrinterOutput output, StandardPrinterOptions options)
{
    private readonly PreludeWriter prelude = new(output, options);

    /// <summary>Writes the summary for one file.</summary>
    /// <param name="file">The file's totals.</param>
    public void WriteFile(FileSearchTotals file)
    {
        switch (options.Mode)
        {
            case OutputMode.Count:
                WriteCount(file, options.MatchesCrossLines ? file.Matches : file.MatchedLines);
                break;
            case OutputMode.CountMatches:
                WriteCount(file, file.Matches);
                break;
            case OutputMode.FilesWithMatches:
                WritePathWhen(file, file.MatchedLines > 0);
                break;
            case OutputMode.FilesWithoutMatch:
                WritePathWhen(file, file.MatchedLines == 0);
                break;
        }
    }

    private void WriteCount(FileSearchTotals file, long count)
    {
        if (count == 0 && !options.IncludeZero)
        {
            return;
        }

        if (options.WithFilename)
        {
            prelude.WriteLinkedPath(Path(file));
            output.Write(options.Null ? (byte)0 : (byte)':');
        }

        output.Write(count.ToString(CultureInfo.InvariantCulture));
        output.Write(options.LineTerminator);
    }

    private void WritePathWhen(FileSearchTotals file, bool shown)
    {
        if (shown)
        {
            prelude.WriteLinkedPath(Path(file));
            output.Write(options.Null ? (byte)0 : options.LineTerminator);
        }
    }

    private PrintedPath Path(FileSearchTotals file) => new(file.Path, PrinterPath.Render(file.Path, options));
}

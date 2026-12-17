using System.Globalization;

namespace Snip.Ripgrep.Printer.Standard;

/// <summary>Writes ripgrep's summary output for one file: <c>-c</c>, <c>--count-matches</c>, <c>-l</c> and <c>--files-without-match</c>.</summary>
/// <param name="stream">The stream written to; summary output does not count as bytes printed in <c>--stats</c>.</param>
/// <param name="options">The printer options.</param>
internal sealed class SummaryWriter(Stream stream, StandardPrinterOptions options)
{
    /// <summary>Writes the summary for one file.</summary>
    /// <param name="file">The file's search result.</param>
    public void WriteFile(FileSearchResult file)
    {
        switch (options.Mode)
        {
            case OutputMode.Count:
                WriteCount(file, file.MatchedLineCount);
                break;
            case OutputMode.CountMatches:
                WriteCount(file, file.MatchCount);
                break;
            case OutputMode.FilesWithMatches:
                WritePathWhen(file, file.MatchedLineCount > 0);
                break;
            case OutputMode.FilesWithoutMatch:
                WritePathWhen(file, file.MatchedLineCount == 0);
                break;
        }
    }

    private void WriteCount(FileSearchResult file, long count)
    {
        if (count == 0 && !options.IncludeZero)
        {
            return;
        }

        if (options.WithFilename)
        {
            stream.Write(PrinterPath.Render(file.Path, options));
            stream.WriteByte(options.Null ? (byte)0 : (byte)':');
        }

        stream.Write(System.Text.Encoding.ASCII.GetBytes(count.ToString(CultureInfo.InvariantCulture) + "\n"));
    }

    private void WritePathWhen(FileSearchResult file, bool shown)
    {
        if (shown)
        {
            stream.Write(PrinterPath.Render(file.Path, options));
            stream.WriteByte(options.Null ? (byte)0 : (byte)'\n');
        }
    }
}

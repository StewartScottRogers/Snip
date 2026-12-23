using Snip.Ripgrep.Printer.Standard;

namespace Snip.Ripgrep.Printer.Json;

/// <summary>
/// Writes ripgrep's <c>--json</c> output: the messages of each file, as <see cref="JsonFilePrinter"/> writes them; then, from
/// <see cref="Finish"/>, one <c>summary</c> message.
/// </summary>
public sealed class JsonPrinter
{
    private readonly Stream stream;
    private readonly TimeProvider timeProvider;
    private readonly byte lineTerminator;
    private readonly long startTimestamp;
    private long bytesPrinted;

    /// <summary>Initializes a new instance of the <see cref="JsonPrinter"/> class.</summary>
    /// <param name="stream">The stream the messages are written to.</param>
    /// <param name="timeProvider">The clock the summary's <c>elapsed_total</c> is measured with.</param>
    /// <param name="lineTerminator">The byte that ends a line: a line feed, or a NUL under <c>--null-data</c>.</param>
    public JsonPrinter(Stream stream, TimeProvider timeProvider, byte lineTerminator = (byte)'\n')
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(timeProvider);
        this.stream = stream;
        this.timeProvider = timeProvider;
        this.lineTerminator = lineTerminator;
        startTimestamp = timeProvider.GetTimestamp();
    }

    /// <summary>Gets the statistics of every file counted so far.</summary>
    public SearchStatistics Statistics { get; } = new();

    /// <summary>
    /// Writes the messages for one searched file, all of its lines at once; a file without a line to print writes none
    /// but still counts in the summary.
    /// </summary>
    /// <param name="file">The file's search result.</param>
    public void Print(FileSearchResult file)
    {
        ArgumentNullException.ThrowIfNull(file);
        JsonFilePrinter printer = new(stream, file.Path, lineTerminator);
        foreach (SearchedLine line in file.Lines)
        {
            printer.PrintLine(line);
        }

        FileSearchTotals totals = file.Totals;
        printer.End(totals);
        CountFile(totals, printer.BytesPrinted);
    }

    /// <summary>Counts in the summary a file whose messages, if any, a <see cref="JsonFilePrinter"/> wrote.</summary>
    /// <param name="file">The file's totals.</param>
    /// <param name="fileBytesPrinted">The bytes <see cref="JsonFilePrinter.BytesPrinted"/> counted for it.</param>
    public void CountFile(FileSearchTotals file, long fileBytesPrinted)
    {
        Statistics.Add(file);
        bytesPrinted += fileBytesPrinted;
    }

    /// <summary>Writes the <c>summary</c> message, whose keys serde_json sorts, and flushes the stream.</summary>
    public void Finish()
    {
        TimeSpan total = timeProvider.GetElapsedTime(startTimestamp);
        stream.Write(new JsonMessageBuilder()
            .Raw("{\"data\":{\"elapsed_total\":").Duration(total, sortedKeys: true)
            .Raw(",\"stats\":{\"bytes_printed\":").Number(bytesPrinted)
            .Raw(",\"bytes_searched\":").Number(Statistics.BytesSearched)
            .Raw(",\"elapsed\":").Duration(Statistics.SearchElapsed, sortedKeys: true)
            .Raw(",\"matched_lines\":").Number(Statistics.MatchedLines)
            .Raw(",\"matches\":").Number(Statistics.Matches)
            .Raw(",\"searches\":").Number(Statistics.FilesSearched)
            .Raw(",\"searches_with_match\":").Number(Statistics.FilesWithMatches)
            .Raw("}},\"type\":\"summary\"}")
            .ToLine());
        stream.Flush();
    }
}

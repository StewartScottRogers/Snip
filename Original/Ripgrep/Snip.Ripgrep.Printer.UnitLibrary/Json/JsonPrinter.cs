using System.Text;
using Snip.Ripgrep.Printer.Standard;

namespace Snip.Ripgrep.Printer.Json;

/// <summary>
/// Writes ripgrep's <c>--json</c> output: for each file with a line to print a <c>begin</c>
/// message, one <c>match</c> or <c>context</c> message per line (or per match that crosses lines) and an <c>end</c> message with
/// the file's statistics; then, from <see cref="Finish"/>, one <c>summary</c> message.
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

    /// <summary>Gets the statistics of every file printed so far.</summary>
    public SearchStatistics Statistics { get; } = new();

    /// <summary>
    /// Writes the messages for one searched file; a file without a line to print writes none
    /// but still counts in the summary.
    /// </summary>
    /// <param name="file">The file's search result.</param>
    public void Print(FileSearchResult file)
    {
        ArgumentNullException.ThrowIfNull(file);
        Statistics.Add(file);
        long matchedLines = file.MatchedLineCount;
        if (file.Lines.Count == 0)
        {
            return;
        }

        byte[] path = Encoding.UTF8.GetBytes(file.Path);
        long filePrinted = Write(new JsonMessageBuilder().Raw("{\"type\":\"begin\",\"data\":{\"path\":").Data(path).Raw("}}"));
        foreach (SearchedLine line in file.Lines.SelectMany(line => line.LineCount > 1 ? MatchedLineGroups.Split(line, lineTerminator) : [line]))
        {
            filePrinted += Write(LineMessage(path, line));
        }

        bytesPrinted += filePrinted;
        Write(new JsonMessageBuilder()
            .Raw("{\"type\":\"end\",\"data\":{\"path\":").Data(path)
            .Raw(",\"binary_offset\":null,\"stats\":{\"elapsed\":").Duration(file.SearchElapsed, sortedKeys: false)
            .Raw(",\"searches\":1,\"searches_with_match\":").Number(matchedLines > 0 ? 1 : 0).Raw(",\"bytes_searched\":").Number(file.BytesSearched)
            .Raw(",\"bytes_printed\":").Number(filePrinted)
            .Raw(",\"matched_lines\":").Number(matchedLines)
            .Raw(",\"matches\":").Number(file.MatchCount)
            .Raw("}}}"));
    }

    /// <summary>Writes the <c>summary</c> message, whose keys serde_json sorts, and flushes the stream.</summary>
    public void Finish()
    {
        TimeSpan total = timeProvider.GetElapsedTime(startTimestamp);
        Write(new JsonMessageBuilder()
            .Raw("{\"data\":{\"elapsed_total\":").Duration(total, sortedKeys: true)
            .Raw(",\"stats\":{\"bytes_printed\":").Number(bytesPrinted)
            .Raw(",\"bytes_searched\":").Number(Statistics.BytesSearched)
            .Raw(",\"elapsed\":").Duration(Statistics.SearchElapsed, sortedKeys: true)
            .Raw(",\"matched_lines\":").Number(Statistics.MatchedLines)
            .Raw(",\"matches\":").Number(Statistics.Matches)
            .Raw(",\"searches\":").Number(Statistics.FilesSearched)
            .Raw(",\"searches_with_match\":").Number(Statistics.FilesWithMatches)
            .Raw("}},\"type\":\"summary\"}"));
        stream.Flush();
    }

    private static JsonMessageBuilder LineMessage(byte[] path, SearchedLine line)
    {
        JsonMessageBuilder message = new JsonMessageBuilder()
            .Raw(line.IsContext ? "{\"type\":\"context\"" : "{\"type\":\"match\"")
            .Raw(",\"data\":{\"path\":").Data(path)
            .Raw(",\"lines\":").Data(line.Bytes)
            .Raw(",\"line_number\":").Number(line.LineNumber)
            .Raw(",\"absolute_offset\":").Number(line.AbsoluteOffset)
            .Raw(",\"submatches\":[");
        for (int index = 0; index < line.Matches.Count; index++)
        {
            MatchSpan match = line.Matches[index];
            message.Raw(index == 0 ? "{\"match\":" : ",{\"match\":").Data(line.Bytes.AsSpan(match.Start, match.End - match.Start));
            if (match.Replacement is byte[] replacement)
            {
                message.Raw(",\"replacement\":").Data(replacement);
            }

            message.Raw(",\"start\":").Number(match.Start).Raw(",\"end\":").Number(match.End).Raw("}");
        }

        return message.Raw("]}}");
    }

    private long Write(JsonMessageBuilder message)
    {
        byte[] line = message.ToLine();
        stream.Write(line);
        return line.Length;
    }
}

using System.Text;
using Snip.Ripgrep.Printer.Standard;

namespace Snip.Ripgrep.Printer.Json;

/// <summary>
/// Writes ripgrep's <c>--json</c> messages for one file as its lines are found: a <c>begin</c> message before the first line, one
/// <c>match</c> or <c>context</c> message per line (or per match that crosses lines), and an <c>end</c> message with the file's
/// statistics. A file without a line to print writes none.
/// </summary>
/// <param name="stream">The stream the messages are written to.</param>
/// <param name="path">The file's path.</param>
/// <param name="lineTerminator">The byte that ends a line: a line feed, or a NUL under <c>--null-data</c>.</param>
public sealed class JsonFilePrinter(Stream stream, string path, byte lineTerminator)
{
    private readonly byte[] pathBytes = Encoding.UTF8.GetBytes(path);

    /// <summary>Gets the bytes of the messages written so far, as ripgrep counts them: without the <c>end</c> message.</summary>
    public long BytesPrinted { get; private set; }

    /// <summary>Writes the file's next line.</summary>
    /// <param name="line">The line.</param>
    public void PrintLine(SearchedLine line)
    {
        ArgumentNullException.ThrowIfNull(line);
        if (BytesPrinted == 0)
        {
            Write(new JsonMessageBuilder().Raw("{\"type\":\"begin\",\"data\":{\"path\":").Data(pathBytes).Raw("}}"));
        }

        IReadOnlyList<SearchedLine> groups = line.LineCount > 1 ? MatchedLineGroups.Split(line, lineTerminator) : [line];
        foreach (SearchedLine group in groups)
        {
            Write(LineMessage(group));
        }
    }

    /// <summary>Writes the <c>end</c> message, if a line was printed. A file whose search failed gets none.</summary>
    /// <param name="file">The file's totals.</param>
    public void End(FileSearchTotals file)
    {
        ArgumentNullException.ThrowIfNull(file);
        if (BytesPrinted == 0)
        {
            return;
        }

        stream.Write(new JsonMessageBuilder()
            .Raw("{\"type\":\"end\",\"data\":{\"path\":").Data(pathBytes)
            .Raw(",\"binary_offset\":").NumberOrNull(file.BinaryOffset).Raw(",\"stats\":{\"elapsed\":").Duration(file.SearchElapsed, sortedKeys: false)
            .Raw(",\"searches\":1,\"searches_with_match\":").Number(file.MatchedLines > 0 ? 1 : 0).Raw(",\"bytes_searched\":").Number(file.BytesSearched)
            .Raw(",\"bytes_printed\":").Number(BytesPrinted)
            .Raw(",\"matched_lines\":").Number(file.MatchedLines)
            .Raw(",\"matches\":").Number(file.Matches)
            .Raw("}}}")
            .ToLine());
    }

    private JsonMessageBuilder LineMessage(SearchedLine line)
    {
        JsonMessageBuilder message = new JsonMessageBuilder()
            .Raw(line.IsContext ? "{\"type\":\"context\"" : "{\"type\":\"match\"")
            .Raw(",\"data\":{\"path\":").Data(pathBytes)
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

    private void Write(JsonMessageBuilder message)
    {
        byte[] line = message.ToLine();
        stream.Write(line);
        BytesPrinted += line.Length;
    }
}

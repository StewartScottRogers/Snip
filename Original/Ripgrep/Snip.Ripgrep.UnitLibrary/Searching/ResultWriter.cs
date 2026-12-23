using System.Globalization;
using System.Text;
using Snip.Ripgrep.Printer.Json;
using Snip.Ripgrep.Printer.Standard;

namespace Snip.Ripgrep.Searching;

/// <summary>
/// Prints what each file's search found, and the totals at the end. Any number of threads may call
/// <see cref="Write"/> at once; each file's output is written whole.
/// </summary>
/// <remarks>
/// Each file is printed into its own buffer, as ripgrep's parallel search does. The separator between files, the binary
/// file message and the totals are therefore written here rather than by <see cref="StandardPrinter"/>, which knows
/// only the lines of one file.
/// </remarks>
internal sealed class ResultWriter
{
    private readonly Stream stream;
    private readonly OutputSettings output;
    private readonly bool isSerial;
    private readonly TimeProvider clock;
    private readonly long started;
    private readonly JsonPrinter jsonPrinter;
    private readonly SearchStatistics statistics = new();
    private readonly Lock writing = new();
    private long bytesPrinted;
    private bool hasWritten;

    /// <summary>Starts the clock of the totals.</summary>
    /// <param name="stream">Standard output.</param>
    /// <param name="output">What is printed.</param>
    /// <param name="isSerial">Whether the run uses one thread; ripgrep then puts no separator before a lone binary file message, nor before the totals.</param>
    /// <param name="clock">The clock.</param>
    public ResultWriter(Stream stream, OutputSettings output, bool isSerial, TimeProvider clock)
    {
        this.stream = stream;
        this.output = output;
        this.isSerial = isSerial;
        this.clock = clock;
        started = clock.GetTimestamp();
        jsonPrinter = new JsonPrinter(stream, clock, output.Printer.LineTerminator);
    }

    /// <summary>Whether a file counts as a match. One whose search did not finish does not.</summary>
    /// <param name="file">What its search found.</param>
    /// <param name="isComplete">Whether the search finished.</param>
    public bool CountsAsMatch(SearchedFile file, bool isComplete)
    {
        bool hasMatch = file.HasMatchingLine && (output.PrintsLines || !file.IsSummarySuppressed);
        return isComplete && hasMatch != output.CountsFilesWithoutMatch;
    }

    /// <summary>Prints one file.</summary>
    /// <param name="file">What its search found.</param>
    /// <param name="isComplete">Whether the search finished. Of one that did not, only the lines found are printed.</param>
    /// <exception cref="IOException">Standard output cannot be written to, such as a pipe whose reader is gone.</exception>
    public void Write(SearchedFile file, bool isComplete)
    {
        if (output.IsJson)
        {
            WriteJson(file, isComplete);
        }
        else if (isComplete || output.PrintsLines)
        {
            WriteText(file, isComplete);
        }

        lock (writing)
        {
            stream.Flush();
        }
    }

    /// <summary>Prints the totals, when they were asked for.</summary>
    /// <exception cref="IOException">Standard output cannot be written to.</exception>
    public void Finish()
    {
        if (output.IsJson)
        {
            jsonPrinter.Finish();
        }
        else if (output.HasStatistics)
        {
            if (!isSerial)
            {
                WriteFileSeparator();
            }

            stream.Write(Encoding.UTF8.GetBytes(FormatTotals()));
        }

        stream.Flush();
    }

    private void WriteJson(SearchedFile file, bool isComplete)
    {
        if (!isComplete)
        {
            return;
        }

        lock (writing)
        {
            if (output.PrintsLines)
            {
                jsonPrinter.Print(file.ToResult());
            }
            else
            {
                jsonPrinter.Statistics.Add(file.ToResult());
            }
        }
    }

    private void WriteText(SearchedFile file, bool isComplete)
    {
        using MemoryStream buffer = new();
        StandardPrinter printer = new(buffer, output.Printer, clock);
        if (output.PrintsLines || !file.IsSummarySuppressed)
        {
            printer.Print(new FileSearchResult(file.Path, file.Lines, file.BytesSearched, file.Elapsed));
        }

        bool hasLines = buffer.Length > 0;
        buffer.Write(BinaryMessage(file, output.Printer));
        long bytesOfText = printer.BytesPrinted + BinaryMessage(file, output.Printer with { Colours = null }).Length;
        lock (writing)
        {
            if (isComplete)
            {
                statistics.Add(file.ToResult());
            }

            if (buffer.Length > 0)
            {
                WriteBuffer(buffer, isSeparated: hasLines || !isSerial);

                // ripgrep counts the bytes of lines, but not those of counts, paths and escape sequences.
                bytesPrinted += bytesOfText;
            }
        }
    }

    private void WriteBuffer(MemoryStream buffer, bool isSeparated)
    {
        if (isSeparated)
        {
            WriteFileSeparator();
        }

        stream.Write(buffer.GetBuffer(), 0, (int)buffer.Length);
        hasWritten = true;
    }

    private void WriteFileSeparator()
    {
        if (hasWritten && output.FileSeparator is byte[] separator)
        {
            // ripgrep's threads end it with a line feed even under --null-data.
            stream.Write([.. separator, isSerial ? output.Printer.LineTerminator : (byte)'\n']);
            bytesPrinted += isSerial ? separator.Length + 1 : 0;
        }
    }

    private byte[] BinaryMessage(SearchedFile file, StandardPrinterOptions printer)
    {
        if (!output.PrintsLines || !file.HasMatchingLine || file.Binary is not BinaryFinding binary)
        {
            return [];
        }

        string text = binary.StoppedSearch ? "WARNING: stopped searching binary file after match" : "binary file matches";
        string message = string.Create(CultureInfo.InvariantCulture, $"{text} (found \"\\0\" byte around offset {binary.Offset})\n");
        return [.. printer.WithFilename ? [.. PathText.Render(file.Path, printer), .. ": "u8] : Array.Empty<byte>(), .. Encoding.UTF8.GetBytes(message)];
    }

    private string FormatTotals()
    {
        double searching = statistics.SearchElapsed.TotalSeconds;
        double total = clock.GetElapsedTime(started).TotalSeconds;
        return string.Create(
            CultureInfo.InvariantCulture,
            $"""

            {statistics.Matches} matches
            {statistics.MatchedLines} matched lines
            {statistics.FilesWithMatches} files contained matches
            {statistics.FilesSearched} files searched
            {bytesPrinted} bytes printed
            {statistics.BytesSearched} bytes searched
            {searching:F6} seconds spent searching
            {total:F6} seconds total

            """).ReplaceLineEndings("\n");
    }
}

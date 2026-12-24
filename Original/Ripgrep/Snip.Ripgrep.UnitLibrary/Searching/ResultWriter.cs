using System.Globalization;
using System.Text;
using Snip.Ripgrep.Printer.Json;
using Snip.Ripgrep.Printer.Standard;

namespace Snip.Ripgrep.Searching;

/// <summary>
/// Prints what sets the files' output apart and ends it, and the totals of the run. Any number of threads may search files at once,
/// each with a <see cref="FilePrinter"/> of its own from <see cref="Open"/>.
/// </summary>
/// <remarks>
/// On one thread a file's lines are on standard output already when <see cref="Write"/> is called; on several they are held in the
/// <see cref="FilePrinter"/>, and written whole. The separator between files, the binary file message and the totals are written here
/// rather than by <see cref="StandardPrinter"/>, which knows only the lines of one file.
/// </remarks>
internal sealed class ResultWriter
{
    private readonly HeldOutputStream stream;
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
    public ResultWriter(HeldOutputStream stream, OutputSettings output, bool isSerial, TimeProvider clock)
    {
        this.stream = stream;
        this.output = output;
        this.isSerial = isSerial;
        this.clock = clock;
        started = clock.GetTimestamp();
        jsonPrinter = new JsonPrinter(stream, clock, output.Printer.LineTerminator);
    }

    /// <summary>Starts a file.</summary>
    /// <param name="path">The path as ripgrep prints it.</param>
    public FilePrinter Open(string path) => new(path, output, isSerial ? stream : null, StartFile);

    /// <summary>Whether a file counts as a match. One whose search did not finish does not.</summary>
    /// <param name="file">What its search found.</param>
    /// <param name="isComplete">Whether the search finished.</param>
    public bool CountsAsMatch(SearchedFile file, bool isComplete)
    {
        bool hasMatch = file.HasMatchingLine && (output.PrintsLines || !file.IsSummarySuppressed);
        return isComplete && hasMatch != output.CountsFilesWithoutMatch;
    }

    /// <summary>Ends a file: prints what comes after its lines, counts it in the totals and, when they were held, prints its lines.</summary>
    /// <param name="printer">What printed its lines.</param>
    /// <param name="file">What its search found.</param>
    /// <param name="isComplete">Whether the search finished. Of one that did not, only the lines found are printed, and nothing is counted.</param>
    /// <exception cref="OutputGoneException">Standard output cannot be written to, such as a pipe whose reader is gone.</exception>
    public void Write(FilePrinter printer, SearchedFile file, bool isComplete)
    {
        if (isComplete)
        {
            printer.End(file);
            WriteBinaryMessage(printer, file);
            lock (writing)
            {
                CountFile(printer, file);
            }
        }

        if (!isSerial)
        {
            WriteHeld(printer.Held);
        }
    }

    /// <summary>Prints the totals, when they were asked for.</summary>
    /// <exception cref="OutputGoneException">Standard output cannot be written to.</exception>
    public void Finish()
    {
        if (output.IsJson)
        {
            jsonPrinter.Finish();
        }
        else if (output.HasStatistics)
        {
            if (!isSerial && hasWritten)
            {
                _ = WriteFileSeparator();
            }

            stream.Write(Encoding.UTF8.GetBytes(FormatTotals()));
        }

        stream.Flush();
    }

    /// <summary>Writes the binary file message after a file's lines. On one thread ripgrep puts no separator before it when there are none.</summary>
    private void WriteBinaryMessage(FilePrinter printer, SearchedFile file)
    {
        byte[] message = BinaryMessage(file, output.Printer);
        if (isSerial)
        {
            hasWritten |= message.Length > 0;
            stream.Write(message);
        }
        else
        {
            printer.Held.Write(message);
        }
    }

    /// <summary>Counts a file in the totals. ripgrep counts the bytes of lines, but not those of counts, paths and escape sequences.</summary>
    private void CountFile(FilePrinter printer, SearchedFile file)
    {
        if (output.IsJson)
        {
            jsonPrinter.CountFile(file.Totals, printer.BytesPrinted);
            return;
        }

        statistics.Add(file.Totals);
        bytesPrinted += printer.BytesPrinted + BinaryMessage(file, output.Printer with { Colours = null }).Length;
    }

    /// <summary>Writes the output of one file whole, so that no other thread's comes between.</summary>
    private void WriteHeld(MemoryStream held)
    {
        lock (writing)
        {
            if (held.Length > 0)
            {
                _ = StartFile();
                stream.Write(held.GetBuffer(), 0, (int)held.Length);
                stream.Flush();
            }
        }
    }

    /// <summary>Writes the separator before a file, unless it is the first with any output.</summary>
    /// <returns>How many bytes ripgrep counts as printed for it.</returns>
    private long StartFile()
    {
        long separatorLength = hasWritten ? WriteFileSeparator() : 0;
        hasWritten = true;
        return separatorLength;
    }

    private long WriteFileSeparator()
    {
        if (output.FileSeparator is not byte[] separator)
        {
            return 0;
        }

        // ripgrep's threads end it with a line feed even under --null-data and --crlf, and do not count it.
        byte[] ending = isSerial ? output.Printer.LineEnding : "\n"u8.ToArray();
        stream.Write([.. separator, .. ending]);
        return isSerial ? separator.Length + ending.Length : 0;
    }

    private byte[] BinaryMessage(SearchedFile file, StandardPrinterOptions printer)
    {
        if (!output.PrintsBinaryMessage || !file.HasMatchingLine || file.Binary is not BinaryFinding binary)
        {
            return [];
        }

        string text = binary.StoppedSearch ? "WARNING: stopped searching binary file after match" : "binary file matches";
        string message = string.Create(CultureInfo.InvariantCulture, $"{text} (found \"\\0\" byte around offset {binary.Offset})\n");
        return [.. printer.WithFilename ? [.. PathText.Render(file.Totals.Path, printer), .. ": "u8] : Array.Empty<byte>(), .. Encoding.UTF8.GetBytes(message)];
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

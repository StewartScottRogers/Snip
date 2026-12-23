using Snip.Ripgrep.Printer.Json;
using Snip.Ripgrep.Printer.Standard;

namespace Snip.Ripgrep.Searching;

/// <summary>Prints and counts the lines of one file while it is being searched. Only one thread uses it.</summary>
/// <remarks>
/// On one thread the lines go to standard output at once, as in ripgrep. On several they are held until the file is done, so
/// that files do not interleave, and <see cref="ResultWriter"/> writes them.
/// </remarks>
internal sealed class FilePrinter : IDisposable
{
    private readonly OutputSettings output;
    private readonly HeldOutputStream? shared;
    private readonly Func<long> writeFileSeparator;
    private readonly StandardPrinter printer;
    private readonly JsonFilePrinter jsonPrinter;
    private long separatorBytes;
    private bool hasPrintedLine;

    /// <summary>Starts a file.</summary>
    /// <param name="path">The path as ripgrep prints it.</param>
    /// <param name="output">What is printed.</param>
    /// <param name="shared">Standard output, when lines are written to it at once; null when they are held.</param>
    /// <param name="writeFileSeparator">Writes to standard output what sets this file apart from the one before, and tells how many bytes that was. It is called before the first line, unless lines are held.</param>
    public FilePrinter(string path, OutputSettings output, HeldOutputStream? shared, Func<long> writeFileSeparator)
    {
        Path = path;
        this.output = output;
        this.shared = shared;
        this.writeFileSeparator = writeFileSeparator;
        Stream target = shared ?? (Stream)Held;
        printer = new StandardPrinter(target, output.Printer, TimeProvider.System);
        jsonPrinter = new JsonFilePrinter(target, path, output.Printer.LineTerminator);
    }

    /// <summary>The path as ripgrep prints it.</summary>
    public string Path { get; }

    /// <summary>What was printed, when it is held until the file is done; otherwise empty.</summary>
    public MemoryStream Held { get; } = new();

    /// <summary>How many lines match so far.</summary>
    public long MatchedLines { get; private set; }

    /// <summary>How many matches are in them.</summary>
    public long Matches { get; private set; }

    /// <summary>The bytes printed so far, as <c>--stats</c> counts them: escape sequences, counts and paths alone are left out.</summary>
    public long BytesPrinted => output.IsJson ? jsonPrinter.BytesPrinted : separatorBytes + printer.BytesPrinted;

    /// <summary>Counts a line and, when lines are printed, prints it.</summary>
    /// <param name="line">The line.</param>
    /// <exception cref="OutputGoneException">Standard output cannot be written to.</exception>
    public void Print(SearchedLine line)
    {
        Count(line);
        if (!output.PrintsLines)
        {
            return;
        }

        if (output.IsJson)
        {
            jsonPrinter.PrintLine(line);
            return;
        }

        if (!hasPrintedLine && shared is not null)
        {
            separatorBytes = writeFileSeparator();
        }

        hasPrintedLine = true;
        printer.PrintLine(Path, line);
    }

    /// <summary>Counts a line that is not printed.</summary>
    /// <param name="line">The line.</param>
    public void Count(SearchedLine line)
    {
        if (!line.IsContext)
        {
            MatchedLines += line.LineCount;
            Matches += line.Matches.Count;
        }
    }

    /// <summary>Prints the separator between two groups of lines, the second of which is then not printed.</summary>
    /// <exception cref="OutputGoneException">Standard output cannot be written to.</exception>
    public void PrintContextBreak() => printer.PrintContextBreak();

    /// <summary>Prints what comes after the last line of a file that was searched as far as it had to be: a count, a path or the last JSON message.</summary>
    /// <param name="file">What the search found.</param>
    /// <exception cref="OutputGoneException">Standard output cannot be written to.</exception>
    public void End(SearchedFile file)
    {
        if (output.IsJson)
        {
            jsonPrinter.End(file.Totals);
        }
        else if (output.PrintsLines || !file.IsSummarySuppressed)
        {
            printer.EndFile(file.Totals);
        }
    }

    /// <summary>Sends what standard output holds back, because the search is about to wait for standard input.</summary>
    public void SendBeforeWaiting() => shared?.SendBeforeWaiting();

    /// <inheritdoc/>
    public void Dispose() => Held.Dispose();
}

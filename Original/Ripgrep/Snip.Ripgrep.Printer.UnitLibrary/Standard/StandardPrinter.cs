using System.Globalization;
using System.Text;

namespace Snip.Ripgrep.Printer.Standard;

/// <summary>Prints ripgrep's output for each searched file - standard lines or a summary mode - and the <c>--stats</c> block at the end.</summary>
public sealed class StandardPrinter
{
    private readonly Stream stream;
    private readonly StandardPrinterOptions options;
    private readonly TimeProvider timeProvider;
    private readonly long startTimestamp;
    private readonly PrinterOutput standardOutput;
    private readonly StandardLineWriter lineWriter;
    private readonly SummaryWriter summaryWriter;

    /// <summary>Initializes a new instance of the <see cref="StandardPrinter"/> class and starts the <c>--stats</c> total clock.</summary>
    /// <param name="stream">The stream the output is written to.</param>
    /// <param name="options">The output options.</param>
    /// <param name="timeProvider">The clock timing the search for <c>--stats</c>' total.</param>
    public StandardPrinter(Stream stream, StandardPrinterOptions options, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(timeProvider);
        this.stream = stream;
        this.options = options;
        this.timeProvider = timeProvider;
        startTimestamp = timeProvider.GetTimestamp();
        bool colour = options.Colours is not null;
        standardOutput = new PrinterOutput(stream, colour);
        lineWriter = new StandardLineWriter(standardOutput, options);
        summaryWriter = new SummaryWriter(new PrinterOutput(stream, colour), options);
    }

    /// <summary>Gets the totals gathered from the files printed so far.</summary>
    public SearchStatistics Statistics { get; } = new();

    /// <summary>Gets the bytes of lines printed so far, as <c>--stats</c> counts them: escape sequences and summary output are left out.</summary>
    public long BytesPrinted => standardOutput.BytesWritten;

    /// <summary>Prints one searched file, all of its lines at once.</summary>
    /// <param name="file">The file's search result.</param>
    public void Print(FileSearchResult file)
    {
        ArgumentNullException.ThrowIfNull(file);
        foreach (SearchedLine line in file.Lines)
        {
            PrintLine(file.Path, line);
        }

        EndFile(file.Totals);
    }

    /// <summary>Prints a file's next line. In a summary mode, which prints no lines, it does nothing.</summary>
    /// <param name="path">The file's path, before <c>--path-separator</c> is applied.</param>
    /// <param name="line">The line.</param>
    public void PrintLine(string path, SearchedLine line)
    {
        if (options.Mode == OutputMode.Standard)
        {
            lineWriter.Write(path, line);
        }
    }

    /// <summary>Prints the separator that comes between two groups of lines, for a group whose lines are not printed.</summary>
    public void PrintContextBreak() => lineWriter.WriteContextBreak();

    /// <summary>Ends a file whose lines, if any, were printed: adds its totals and, in a summary mode, prints its count or path.</summary>
    /// <param name="file">The file's totals.</param>
    public void EndFile(FileSearchTotals file)
    {
        Statistics.Add(file);
        lineWriter.EndFile();
        summaryWriter.WriteFile(file);
    }

    /// <summary>Ends the output, printing the <c>--stats</c> block when it was asked for.</summary>
    public void Finish()
    {
        if (!options.Stats)
        {
            return;
        }

        TimeSpan total = timeProvider.GetElapsedTime(startTimestamp);
        StringBuilder block = new();
        block.Append(CultureInfo.InvariantCulture, $"\n{Statistics.Matches} matches\n")
            .Append(CultureInfo.InvariantCulture, $"{Statistics.MatchedLines} matched lines\n")
            .Append(CultureInfo.InvariantCulture, $"{Statistics.FilesWithMatches} files contained matches\n")
            .Append(CultureInfo.InvariantCulture, $"{Statistics.FilesSearched} files searched\n")
            .Append(CultureInfo.InvariantCulture, $"{BytesPrinted} bytes printed\n")
            .Append(CultureInfo.InvariantCulture, $"{Statistics.BytesSearched} bytes searched\n")
            .Append(CultureInfo.InvariantCulture, $"{Statistics.SearchElapsed.TotalSeconds:F6} seconds spent searching\n")
            .Append(CultureInfo.InvariantCulture, $"{total.TotalSeconds:F6} seconds total\n");
        stream.Write(Encoding.UTF8.GetBytes(block.ToString()));
        stream.Flush();
    }
}

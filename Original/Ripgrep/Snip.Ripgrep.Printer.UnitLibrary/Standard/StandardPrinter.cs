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

    /// <summary>Prints one searched file.</summary>
    /// <param name="file">The file's search result.</param>
    public void Print(FileSearchResult file)
    {
        ArgumentNullException.ThrowIfNull(file);
        Statistics.Add(file);
        if (options.Mode == OutputMode.Standard)
        {
            lineWriter.WriteFile(file);
        }
        else
        {
            summaryWriter.WriteFile(file);
        }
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

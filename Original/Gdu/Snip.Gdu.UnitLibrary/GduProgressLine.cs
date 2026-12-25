using System.Globalization;
using Snip.Command.Abstractions;
using Snip.Gdu.Options;
using Snip.Gdu.Report.Json;
using Snip.Gdu.Report.Text;
using Snip.Gdu.Report.Text.Colour;
using Snip.Gdu.Scanner;

namespace Snip.Gdu;

/// <summary>
/// The line gdu shows at a terminal, without <c>-p</c>, while it scans, reads an export or writes one, and blanks before anything
/// else is printed (ADR-0414). Anywhere else nothing is written and the work just runs.
/// </summary>
internal sealed class GduProgressLine
{
    private const string BrailleFrames = "⠇⠏⠋⠙⠹⠸⠼⠴⠦⠧";
    private const string AsciiFrames = "-\\|/";

    // An export's line is blanked by an escape sequence, whatever -c and NO_COLOR say; the others by spaces.
    private const string EscapeBlank = "\r\u001b[2K";
    private static readonly string ScanBlank = "\r" + new string(' ', 100);
    private static readonly string ReadingBlank = "\r" + new string(' ', 40);

    private readonly TimeProvider clock;
    private readonly TextWriter output;
    private readonly string frames;
    private readonly TextListingOptions sizeText;
    private readonly BoldColourText? colours;

    private GduProgressLine(GduOptions options, GduEnvironment environment, SnipInvocation invocation, TextListingOptions sizeText)
    {
        clock = environment.Clock;
        output = invocation.Output;
        frames = options.NoUnicode ? AsciiFrames : BrailleFrames;
        this.sizeText = sizeText;
        colours = GduTerminalColours.Choose(options, environment, invocation);
    }

    /// <summary>Gets what the scan counts for the line.</summary>
    public ScanTally Tally { get; } = new();

    /// <summary>
    /// Gives the line of a run without the terminal UI when gdu shows one. Unlike gdu, an export to standard output has none: gdu
    /// writes its line into the export there.
    /// </summary>
    /// <param name="options">The run's options.</param>
    /// <param name="environment">The machine.</param>
    /// <param name="invocation">The run's streams.</param>
    /// <param name="sizeText">How the line writes a size.</param>
    /// <returns>The line, or <see langword="null"/> when the run shows none.</returns>
    public static GduProgressLine? Choose(GduOptions options, GduEnvironment environment, SnipInvocation invocation, TextListingOptions sizeText)
    {
        if (options.NoProgress || options.OutputFile == GduDiskRun.StandardOutputName || !environment.OutputIsTerminal(invocation))
        {
            return null;
        }

        if (options.OutputFile.Length > 0)
        {
            environment.EnableConsoleEscapes();
        }

        return new GduProgressLine(options, environment, invocation, sizeText);
    }

    /// <summary>Scans for a listing. As in gdu, the line is blanked after a scan too short to show it as well, but not when there was nothing to scan.</summary>
    /// <param name="scan">Runs the scan.</param>
    /// <returns>What the scan gave.</returns>
    public ScanOutcome ScanForListing(Func<ScanOutcome> scan) => Scan(scan, ScanBlank, ScanBlank + "\r", blanksAfterScan: true);

    /// <summary>Scans for an export. As in gdu, a line shown stays until <see cref="WriteExport"/> replaces it, unless there is no directory to export.</summary>
    /// <param name="scan">Runs the scan.</param>
    /// <returns>What the scan gave.</returns>
    public ScanOutcome ScanForExport(Func<ScanOutcome> scan) => Scan(scan, EscapeBlank, EscapeBlank, blanksAfterScan: false);

    /// <summary>Writes the export, showing a line that says so.</summary>
    /// <param name="write">Writes it.</param>
    /// <returns>What <paramref name="write"/> gave.</returns>
    public IReadOnlyList<string>? WriteExport(Func<IReadOnlyList<string>?> write)
    {
        SpinnerLine line = new(clock, output, frames, EscapeBlank, () => "Writing output file...");
        try
        {
            IReadOnlyList<string>? error = line.SpinWhile(write);
            WriteUnlessWritten(line);
            return error;
        }
        finally
        {
            if (line.IsWritten)
            {
                BlankLast(EscapeBlank);
            }
        }
    }

    /// <summary>Reads an export, showing a line that says so. As in gdu, none is shown for a file that cannot be opened.</summary>
    /// <param name="read">Reads it.</param>
    /// <returns>What <paramref name="read"/> gave.</returns>
    public JsonImportOutcome ReadExport(Func<JsonImportOutcome> read)
    {
        SpinnerLine line = new(clock, output, frames, ReadingBlank, () => "Reading analysis from file...");
        try
        {
            JsonImportOutcome outcome = line.SpinWhile(read);
            if (outcome.IsOpened)
            {
                WriteUnlessWritten(line);
            }

            return outcome;
        }
        finally
        {
            if (line.IsWritten)
            {
                BlankLast(ReadingBlank + "\r");
            }
        }
    }

    private ScanOutcome Scan(Func<ScanOutcome> scan, string blank, string lastBlank, bool blanksAfterScan)
    {
        SpinnerLine line = new(clock, output, frames, blank, ScanText);
        bool isScanned = false;
        try
        {
            ScanOutcome outcome = line.SpinWhile(scan);
            isScanned = outcome.Root is DiskDirectory;
            return outcome;
        }
        finally
        {
            if (isScanned ? blanksAfterScan : line.IsWritten)
            {
                BlankLast(lastBlank);
            }
        }
    }

    // gdu writes the line before it starts, so also for work that is over at once.
    private static void WriteUnlessWritten(SpinnerLine line)
    {
        if (!line.IsWritten)
        {
            line.Write();
        }
    }

    // Reaches the terminal before what is then written to standard error.
    private void BlankLast(string blank)
    {
        output.Write(blank);
        output.Flush();
    }

    private string ScanText()
    {
        if (Tally.AddsUpTotals)
        {
            return "Calculating disk usage...";
        }

        string count = Tally.ItemCount.ToString("N0", CultureInfo.InvariantCulture);
        return colours is null
            ? $"Scanning... Total items: {count} size: {DiskSizeText.Format(Tally.DiskUsage, sizeText)}"
            : $"Scanning... Total items: {colours.Red(count)} size: {ColouredSizeText.FormatSize(Tally.DiskUsage, sizeText, colours)}";
    }
}

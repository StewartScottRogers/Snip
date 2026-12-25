using System.Globalization;
using Snip.Ripgrep.Logging;
using Snip.Ripgrep.Matcher;
using Snip.Ripgrep.Printer.Standard;
using Snip.Ripgrep.Searcher.Preprocessing;
using Snip.Ripgrep.Searcher.Search;
using Snip.Ripgrep.Selecting;

namespace Snip.Ripgrep.Searching;

/// <summary>Opens and searches one file at a time. Any number of threads may call it at once.</summary>
/// <param name="matcher">Selects lines.</param>
/// <param name="inputs">How files are read.</param>
/// <param name="output">What is printed.</param>
/// <param name="opener">Starts the <c>--pre</c> program or decompressor of a file; null when neither <c>--pre</c> nor <c>-z</c> is given.</param>
/// <param name="standardInput">Standard input.</param>
/// <param name="environment">The machine.</param>
/// <param name="messages">Where files that cannot be read are reported.</param>
/// <param name="log">Where <c>--trace</c> tells how files are searched and <c>--debug</c> why a search stops; null without them.</param>
internal sealed class FileSearcher(
    RipgrepMatcher matcher, InputSettings inputs, OutputSettings output, PreprocessedInputOpener? opener, StandardInput standardInput, RipgrepEnvironment environment, RipgrepMessages messages, RipgrepLog? log)
{
    private readonly Lock opening = new();

    /// <summary>Searches a file and prints its lines as they are found. When it cannot be read to its end the reason is reported, and what was printed before stays.</summary>
    /// <param name="haystack">The file.</param>
    /// <param name="file">Prints and counts the file's lines.</param>
    /// <param name="isComplete">Whether it was read as far as the search needed.</param>
    /// <exception cref="OutputGoneException">Standard output cannot be written to.</exception>
    public SearchedFile Search(Haystack haystack, FilePrinter file, out bool isComplete)
    {
        long started = environment.Clock.GetTimestamp();
        BinaryDetection detection = inputs.DetectionFor(haystack);
        log?.Write(LogSource.BinaryDetection, $"{haystack.Path}: binary detection: BinaryDetection({Describe(detection)})");
        MatchReporter reporter = new(matcher, output, file, inputs.Replacement, inputs.InvertsMatch, detection);
        long searched = 0;
        isComplete = false;
        try
        {
            searched = SearchStream(haystack, file, detection, reporter);
            isComplete = true;
        }
        catch (Exception failure) when (failure is ChildProcessFailedException or PatternSearchException or WholeTextTooLargeException)
        {
            // A --pre program's standard error has lines of its own.
            messages.ReportErrorLines($"{messages.Quotable(haystack.Path)}: {failure.Message}");
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            messages.ReportError($"{haystack.Path}: {FileSystemErrorText.Describe(failure, environment.IsWindows)}");
        }

        FileSearchTotals totals = new(haystack.Path, file.MatchedLines, file.Matches, searched, environment.Clock.GetElapsedTime(started))
        {
            BinaryOffset = reporter.Binary?.Offset,
        };
        return new SearchedFile(totals, reporter.Binary);
    }

    private long SearchStream(Haystack haystack, FilePrinter file, BinaryDetection detection, MatchReporter reporter)
    {
        using Stream stream = Open(haystack);
        bool isMapped = IsMappedByRipgrep(stream);
        reporter.LooksInReportedLines = (isMapped || matcher.SearchesAcrossLines) && detection != BinaryDetection.None;
        SearcherOptions options = inputs.Searcher with
        {
            BinaryDetection = detection,
            DetectBinaryInFirstBufferOnly = isMapped,
            BeforeRead = haystack.IsStandardInput ? file.SendBeforeWaiting : null,
        };
        long searched = Report(stream, options, reporter);
        LogStop(haystack.Path, reporter.Binary);
        (stream as ChildProcessInput)?.Finish();
        return searched;
    }

    private static string Describe(BinaryDetection detection) => detection == BinaryDetection.None ? "None" : detection + "(0)";

    private void LogStop(string path, BinaryFinding? binary)
    {
        if (log is not null && binary is { StoppedSearch: true })
        {
            log.Write(StopSource(), string.Create(CultureInfo.InvariantCulture, $"ignoring {path}: found binary data at offset {binary.Offset}"));
        }
    }

    // Each of rg's printers says it for itself.
    private LogSource StopSource()
    {
        if (output.IsJson)
        {
            return LogSource.BinaryInJson;
        }

        return output.PrintsLines ? LogSource.BinaryInLines : LogSource.BinaryInSummary;
    }

    // rg maps a file only when it needs no decoding.
    private bool IsMappedByRipgrep(Stream stream) =>
        inputs.UsesMemoryMap && stream is FileStream { CanSeek: true } opened && !inputs.StartsWithByteOrderMark(opened);

    private long Report(Stream stream, SearcherOptions options, MatchReporter reporter)
    {
        SearchProgress progress = new();
        foreach (SearchEvent found in new LineSearcher(matcher, options).Search(stream, progress))
        {
            if (!reporter.Accept(found))
            {
                break;
            }
        }

        return output.HasStatistics ? CountSearched(progress, reporter) : 0;
    }

    // A NUL byte that ripgrep finds in a line it reports, rather than in what it reads, ends the count.
    private static long CountSearched(SearchProgress progress, MatchReporter reporter)
    {
        long searched = progress.CountSearchedBytes();
        return reporter is { LooksInReportedLines: true, Binary: BinaryFinding binary } ? Math.Min(searched, binary.Offset) : searched;
    }

    private Stream Open(Haystack haystack)
    {
        if (haystack.IsStandardInput)
        {
            return new RustBufferedInput(standardInput.Open(), environment.IsWindows ? RustBufferedInput.WindowsCapacity : RustBufferedInput.UnixCapacity);
        }

        return (Stream?)StartProgram(haystack.Path) ?? OpenFile(haystack.FullPath);
    }

    private ChildProcessInput? StartProgram(string path)
    {
        if (opener is null)
        {
            return null;
        }

        // The opener keeps a list of messages, which only one thread may add to at a time.
        lock (opening)
        {
            return opener.Open(path);
        }
    }

    /// <summary>Opens a file to read from its start, whoever else has it open.</summary>
    /// <param name="fullPath">The file.</param>
    internal static FileStream OpenFile(string fullPath) =>
        new(fullPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, bufferSize: 0, FileOptions.SequentialScan);
}

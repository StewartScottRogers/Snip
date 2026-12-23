using Snip.Ripgrep.Matcher;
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
internal sealed class FileSearcher(
    RipgrepMatcher matcher, InputSettings inputs, OutputSettings output, PreprocessedInputOpener? opener, StandardInput standardInput, RipgrepEnvironment environment, RipgrepMessages messages)
{
    private readonly Lock opening = new();

    /// <summary>Searches a file. When it cannot be read to its end the reason is reported and what was found before is returned.</summary>
    /// <param name="haystack">The file.</param>
    /// <param name="isComplete">Whether it was read as far as the search needed.</param>
    public SearchedFile Search(Haystack haystack, out bool isComplete)
    {
        long started = environment.Clock.GetTimestamp();
        BinaryDetection detection = inputs.DetectionFor(haystack);
        LineCollector collector = new(matcher, output, inputs.Replacement, inputs.InvertsMatch, detection);
        long searched = 0;
        isComplete = false;
        try
        {
            using Stream stream = Open(haystack);
            bool isMapped = inputs.UsesMemoryMap && stream is FileStream file && !inputs.StartsWithByteOrderMark(file);
            collector.LooksInReportedLines = (isMapped || matcher.SearchesAcrossLines) && detection != BinaryDetection.None;
            searched = Collect(stream, inputs.Searcher with { BinaryDetection = detection, DetectBinaryInFirstBufferOnly = isMapped }, collector);
            (stream as ChildProcessInput)?.Finish();
            isComplete = true;
        }
        catch (Exception failure) when (failure is ChildProcessFailedException or PatternTimeoutException or WholeTextTooLargeException)
        {
            messages.ReportError($"{haystack.Path}: {failure.Message}");
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            messages.ReportError($"{haystack.Path}: {FileSystemErrorText.Describe(failure, environment.IsWindows)}");
        }

        return new SearchedFile(haystack.Path, collector.Lines, collector.UnprintedMatch, collector.Binary, searched, environment.Clock.GetElapsedTime(started));
    }

    private long Collect(Stream stream, SearcherOptions options, LineCollector collector)
    {
        CountingStream counted = new(stream);
        foreach (SearchEvent found in new LineSearcher(matcher, options).Search(counted))
        {
            if (!collector.Accept(found))
            {
                break;
            }
        }

        return CountSearched(counted, options, collector);
    }

    private static long CountSearched(CountingStream counted, SearcherOptions options, LineCollector collector)
    {
        bool readEverything = counted.ReachedEnd || counted.BytesRead >= options.MaxBytes;
        long reached = readEverything ? counted.BytesRead - MarkLength(counted, options) : collector.LastLineEnd;

        // Reading on past a NUL byte, ripgrep counts all it read unless the file is mapped.
        bool countsPastBinary = !collector.LooksInReportedLines && options.BinaryDetection == BinaryDetection.Convert;
        return collector.Binary is BinaryFinding binary && !countsPastBinary ? Math.Min(reached, binary.Offset) : reached;
    }

    // The searcher drops a UTF-8 byte-order mark before it counts, unless -E none keeps it.
    private static int MarkLength(CountingStream counted, SearcherOptions options) =>
        counted.StartsWithUtf8Mark && !ReferenceEquals(options.Encoding, SearchEncoding.None) ? 3 : 0;

    private Stream Open(Haystack haystack)
    {
        if (haystack.IsStandardInput)
        {
            return standardInput.Open();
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

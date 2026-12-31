using Snip.Cancellation;
using Snip.Command.Abstractions;
using Snip.Ripgrep.Logging;
using Snip.Ripgrep.Matcher;
using Snip.Ripgrep.Options.FileTypes;
using Snip.Ripgrep.Options.Flags;
using Snip.Ripgrep.Printer.Colours;
using Snip.Ripgrep.Searcher.Preprocessing;
using Snip.Ripgrep.Searcher.Search;
using Snip.Ripgrep.Searching;
using Snip.Ripgrep.Selecting;

namespace Snip.Ripgrep;

/// <summary>One run of <c>snip search</c> that searches files or lists them, in the order rg 16.0.0 checks and reports things.</summary>
/// <param name="settings">The parsed settings.</param>
/// <param name="encoding">The encoding files are read in.</param>
/// <param name="messages">Writes messages to standard error.</param>
/// <param name="log">Writes the messages of <c>--debug</c> and <c>--trace</c>; null without them.</param>
/// <param name="invocation">The arguments and standard streams.</param>
/// <param name="environment">The machine.</param>
/// <param name="calls">Makes the reads of standard input stop when the run is cancelled.</param>
internal sealed class RipgrepRun(
    RipgrepSettings settings, SearchEncoding encoding, RipgrepMessages messages, RipgrepLog? log, SnipInvocation invocation, RipgrepEnvironment environment, CancellableCalls calls)
{
    private const int Matched = 0;
    private const int NothingMatched = 1;
    private const int Failed = 2;

    private const string NothingSearched =
        "No files were searched, which means ripgrep probably applied a filter you didn't expect.\n"
        + "Running with --debug will show why files are being skipped.";

    private readonly StandardInput input = new(calls.Watch(invocation.Input));

    private int foundFiles;
    private int matchedFiles;
    private volatile bool isReaderGone;

    /// <summary>Searches or lists the files and returns rg's exit code.</summary>
    /// <exception cref="RipgrepStoppedException">Something is wrong with the command line, so nothing is searched.</exception>
    public int Run()
    {
        bool searches = settings.RunMode == RipgrepRunMode.Search;
        IReadOnlyList<string> patterns = searches ? SearchPatterns.Read(settings, input, environment) : [];
        SearchPaths paths = SearchPaths.Read(settings, input, () => environment.InputIsReadable(invocation), environment, log);
        bool toTerminal = environment.OutputIsTerminal(invocation);
        LogHyperlinkFormat(log, settings, environment);
        OutputSettings output = OutputSettings.From(settings, paths, RipgrepPrinterColours.Resolve(settings, environment, toTerminal), toTerminal);
        InputSettings inputs = InputSettings.From(settings, encoding, paths, environment.WorkingDirectory);
        FileTypeMatcher types = FileTypes.Read(settings).Build();
        EntryRules rules = new(new OverrideGlobs(settings.Globs, settings.CaseInsensitiveGlobs, settings.GlobCaseInsensitive, environment.WorkingDirectory, environment.IsWindows), types, settings.Hidden);
        WalkSettings walk = WalkSettings.From(settings, paths, SearchThreads.Count(settings, paths.IsOneFile, environment, log));
        if (searches && !CanMatch(patterns))
        {
            return NothingMatched;
        }

        if (searches)
        {
            Search(walk, rules, new SearchParts(patterns, inputs, output));
        }
        else
        {
            ListFiles(walk, rules, output);
        }

        return ExitCode();
    }

    /// <summary>Logs the <c>--hyperlink-format</c>, as rg does whatever it goes on to do.</summary>
    /// <param name="log">The log; null for none.</param>
    /// <param name="settings">The parsed settings.</param>
    /// <param name="environment">The machine.</param>
    public static void LogHyperlinkFormat(RipgrepLog? log, RipgrepSettings settings, RipgrepEnvironment environment) =>
        log?.Write(LogSource.HyperlinkFormat, "hyperlink format: " + RustDebugText.Quote(HyperlinkFormat.Parse(settings.HyperlinkFormat ?? "none", environment.IsWindows).ToString()));

    private bool CanMatch(IReadOnlyList<string> patterns) => settings.MaxCount != 0 && (patterns.Count > 0 || settings.InvertMatch);

    private int ExitCode()
    {
        if (matchedFiles > 0 && (settings.Quiet || !messages.HasFailed))
        {
            return Matched;
        }

        return messages.HasFailed ? Failed : NothingMatched;
    }

    private void Search(WalkSettings walk, EntryRules rules, SearchParts parts)
    {
        // On one thread rg reads the --ignore-file files before the pattern, on several after it.
        WalkedIgnoreRules? ignoreRules = walk.IsSerial ? OpenIgnoreRules(walk) : null;
        RipgrepMatcher matcher = MatcherBuilder.Build(settings, parts.Patterns, environment.BacktrackingLimit, invocation.Cancellation);
        OutputSettings output = parts.Output.For(matcher.SearchesAcrossLines);
        FileSearcher searcher = new(
            matcher,
            parts.Inputs with { Searcher = parts.Inputs.Searcher with { WholeTextLimit = environment.WholeTextLimit } },
            output,
            MatcherBuilder.BuildOpener(settings, environment, log),
            input,
            environment,
            messages,
            log);
        ResultWriter writer = new(new HeldOutputStream(Utf8TextStream.For(invocation.Output), BufferMode(walk.IsSerial)), output, walk.IsSerial, environment.Clock);
        try
        {
            VisitFiles(walk, rules, ignoreRules ?? OpenIgnoreRules(walk), haystack =>
            {
                if (walk.IsSerial)
                {
                    return SearchFileAsPrinted(haystack, searcher, writer, output.StopsAtFirstFile);
                }

                return isReaderGone ? haystack.IsExplicit : SearchFile(haystack, searcher, writer, output.StopsAtFirstFile);
            });
            if (walk.Paths.IsImplicit && foundFiles == 0)
            {
                messages.ReportErrorLines(NothingSearched);
            }

            writer.Finish();
        }
        catch (OutputGoneException)
        {
            // Standard output is a pipe whose reader has seen enough, as head has. ripgrep ends quietly too.
        }
        catch (OutputUnwritableException)
        {
            // Only the totals and what was still held are left. ripgrep drops a failure to write them.
        }
    }

    /// <summary>When output is written. On several threads each file is written whole, whatever <c>--line-buffered</c> says.</summary>
    private RipgrepBufferMode BufferMode(bool isSerial)
    {
        if (!isSerial)
        {
            return RipgrepBufferMode.Block;
        }

        return settings.BufferMode == RipgrepBufferMode.Auto && environment.OutputIsTerminal(invocation) ? RipgrepBufferMode.Line : settings.BufferMode;
    }

    /// <summary>Searches one of several files at once, and prints what was found.</summary>
    /// <returns>Whether the walk goes on.</returns>
    /// <remarks>
    /// When the reader of the output has gone, rg has counted the file by then, and the other paths of the command line are still looked at, so a missing one is reported.
    /// </remarks>
    private bool SearchFile(Haystack haystack, FileSearcher searcher, ResultWriter writer, bool stopsAtFirstFile)
    {
        using FilePrinter printer = writer.Open(haystack.Path);
        SearchedFile file = searcher.Search(haystack, printer, out bool isComplete);
        bool counts = writer.CountsAsMatch(file, isComplete);
        CountMatch(counts);
        try
        {
            writer.Write(printer, file, isComplete);
        }
        catch (OutputGoneException)
        {
            isReaderGone = true;
            return haystack.IsExplicit;
        }
        catch (OutputUnwritableException failure)
        {
            ReportUnwritable(haystack, failure);
        }

        return !(counts && stopsAtFirstFile);
    }

    /// <summary>Searches one file on the only thread, printing what it finds as it goes.</summary>
    /// <returns>Whether the walk goes on.</returns>
    /// <remarks>A file whose lines cannot be written is reported, is not counted as a match, and the walk goes on, as in ripgrep.</remarks>
    /// <exception cref="OutputGoneException">The reader of the output has gone, which on one thread ends the run.</exception>
    private bool SearchFileAsPrinted(Haystack haystack, FileSearcher searcher, ResultWriter writer, bool stopsAtFirstFile)
    {
        using FilePrinter printer = writer.Open(haystack.Path);
        try
        {
            SearchedFile file = searcher.Search(haystack, printer, out bool isComplete);
            bool counts = writer.CountsAsMatch(file, isComplete);
            writer.Write(printer, file, isComplete);
            CountMatch(counts);
            return !(counts && stopsAtFirstFile);
        }
        catch (OutputUnwritableException failure)
        {
            ReportUnwritable(haystack, failure);
            return true;
        }
    }

    private void ReportUnwritable(Haystack haystack, OutputUnwritableException failure) =>
        messages.ReportError($"{haystack.Path}: {FileSystemErrorText.Describe(failure.Cause, environment.IsWindows)}");

    private void ListFiles(WalkSettings walk, EntryRules rules, OutputSettings output)
    {
        Lock writing = new();
        using HeldOutputStream stream = new(Utf8TextStream.For(invocation.Output), RipgrepBufferMode.Block);
        try
        {
            VisitFiles(walk, rules, OpenIgnoreRules(walk), haystack =>
            {
                CountMatch(true);
                if (settings.Quiet)
                {
                    return false;
                }

                byte[] line = PathText.RenderLine(haystack.Path, output.Printer);
                lock (writing)
                {
                    stream.Write(line);
                }

                return true;
            });
            FlushList(stream);
        }
        catch (OutputGoneException)
        {
            // As in a search, the reader of a pipe has seen enough.
        }
        catch (OutputUnwritableException failure)
        {
            // rg ends the listing and says so, even under --no-messages.
            messages.ReportUnsilenceableError(FileSystemErrorText.Describe(failure.Cause, environment.IsWindows));
        }
    }

    private static void FlushList(HeldOutputStream stream)
    {
        try
        {
            stream.Flush();
        }
        catch (OutputUnwritableException)
        {
            // A list that rg holds whole until its end is dropped without a word.
        }
    }

    private WalkedIgnoreRules OpenIgnoreRules(WalkSettings walk) =>
        new(IgnoreSettings.From(settings, environment), walk, environment, new IgnoreErrorReport(messages, environment.IsWindows), log);

    private void VisitFiles(WalkSettings walk, EntryRules rules, WalkedIgnoreRules ignoreRules, Func<Haystack, bool> visit)
    {
        List<Haystack>? collected = HaystackSort.NeedsEveryFile(settings.Sort) ? [] : null;
        WalkedFileFilter filter = new(
            settings.Follow,
            settings.MaxFilesize,
            settings.RunMode == RipgrepRunMode.Search ? environment.FindOutputFile(invocation) : null,
            path => environment.Disk.Follow(path).Identity,
            environment.IsRegularFile,
            environment.IsWindows);
        new HaystackWalk(walk, rules, ignoreRules, filter, environment, messages, log, haystack =>
        {
            Interlocked.Increment(ref foundFiles);
            if (collected is null)
            {
                return visit(haystack);
            }

            collected.Add(haystack);
            return true;
        }).Run(invocation.Cancellation);
        if (collected is not null)
        {
            _ = HaystackSort.Sort(collected, settings.Sort!).All(visit);
        }
    }

    private void CountMatch(bool counts)
    {
        if (counts)
        {
            Interlocked.Increment(ref matchedFiles);
        }
    }

    /// <summary>What a search is made of.</summary>
    /// <param name="Patterns">The patterns.</param>
    /// <param name="Inputs">How files are read.</param>
    /// <param name="Output">What is printed.</param>
    private sealed record SearchParts(IReadOnlyList<string> Patterns, InputSettings Inputs, OutputSettings Output);
}

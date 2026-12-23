using Snip.Command.Abstractions;
using Snip.Ripgrep.Matcher;
using Snip.Ripgrep.Options.FileTypes;
using Snip.Ripgrep.Options.Flags;
using Snip.Ripgrep.Searcher.Search;
using Snip.Ripgrep.Searching;
using Snip.Ripgrep.Selecting;

namespace Snip.Ripgrep;

/// <summary>One run of <c>snip search</c> that searches files or lists them, in the order rg 16.0.0 checks and reports things.</summary>
/// <param name="settings">The parsed settings.</param>
/// <param name="invocation">The arguments and standard streams.</param>
/// <param name="environment">The machine.</param>
internal sealed class RipgrepRun(RipgrepSettings settings, SnipInvocation invocation, RipgrepEnvironment environment)
{
    private const int Matched = 0;
    private const int NothingMatched = 1;
    private const int Failed = 2;

    private const string NothingSearched =
        "No files were searched, which means ripgrep probably applied a filter you didn't expect.\n"
        + "Running with --debug will show why files are being skipped.";

    private readonly RipgrepMessages messages = new(invocation.Error, !settings.NoMessages, !settings.NoIgnoreMessages);
    private readonly StandardInput input = new(invocation.Input);

    private int foundFiles;
    private int matchedFiles;
    private volatile bool isReaderGone;

    /// <summary>Searches or lists the files and returns rg's exit code.</summary>
    /// <exception cref="RipgrepStoppedException">Something is wrong with the command line, so nothing is searched.</exception>
    public int Run()
    {
        SearchEncoding encoding = InputSettings.ReadEncoding(settings.Encoding, EncodingFlag());
        bool searches = settings.RunMode == RipgrepRunMode.Search;
        IReadOnlyList<string> patterns = searches ? SearchPatterns.Read(settings, input, environment) : [];
        SearchPaths paths = SearchPaths.Read(settings, input, () => environment.InputIsReadable(invocation), environment);
        bool toTerminal = environment.OutputIsTerminal(invocation);
        OutputSettings output = OutputSettings.From(settings, paths, RipgrepPrinterColours.Resolve(settings, environment, toTerminal), toTerminal);
        InputSettings inputs = InputSettings.From(settings, encoding, paths, environment.WorkingDirectory);
        FileTypeMatcher types = FileTypes.Read(settings).Build();
        EntryRules rules = new(new OverrideGlobs(settings.Globs, settings.CaseInsensitiveGlobs, settings.GlobCaseInsensitive, environment.WorkingDirectory), types, settings.Hidden);
        WalkSettings walk = WalkSettings.From(settings, paths, SearchThreads.Count(settings, paths, environment));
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
        RipgrepMatcher matcher = MatcherBuilder.Build(settings, parts.Patterns, environment.BacktrackingLimit);
        OutputSettings output = parts.Output.For(matcher.SearchesAcrossLines);
        FileSearcher searcher = new(
            matcher,
            parts.Inputs with { Searcher = parts.Inputs.Searcher with { WholeTextLimit = environment.WholeTextLimit } },
            output,
            MatcherBuilder.BuildOpener(settings, environment),
            input,
            environment,
            messages);
        ResultWriter writer = new(new BufferedStream(Utf8TextStream.For(invocation.Output)), output, walk.IsSerial, environment.Clock);
        try
        {
            VisitFiles(walk, rules, haystack => isReaderGone ? haystack.IsExplicit : SearchFile(haystack, searcher, writer, walk.IsSerial, output.StopsAtFirstFile));
            if (walk.Paths.IsImplicit && foundFiles == 0)
            {
                messages.ReportError(NothingSearched);
            }

            writer.Finish();
        }
        catch (IOException)
        {
            // Standard output is a pipe whose reader has seen enough, as head has. ripgrep ends quietly too.
        }
    }

    /// <summary>Searches one file and prints what was found.</summary>
    /// <returns>Whether the walk goes on.</returns>
    /// <remarks>
    /// When the reader of the output has gone, rg on one thread stops there, without counting the file. On several threads it has
    /// counted the file by then, and the other paths of the command line are still looked at, so a missing one is reported.
    /// </remarks>
    private bool SearchFile(Haystack haystack, FileSearcher searcher, ResultWriter writer, bool isSerial, bool stopsAtFirstFile)
    {
        SearchedFile file = searcher.Search(haystack, out bool isComplete);
        bool counts = writer.CountsAsMatch(file, isComplete);
        CountMatch(counts && !isSerial);
        try
        {
            writer.Write(file, isComplete);
        }
        catch (IOException) when (!isSerial)
        {
            isReaderGone = true;
            return haystack.IsExplicit;
        }

        CountMatch(counts && isSerial);
        return !(counts && stopsAtFirstFile);
    }

    private void ListFiles(WalkSettings walk, EntryRules rules, OutputSettings output)
    {
        Lock writing = new();
        try
        {
            using BufferedStream stream = new(Utf8TextStream.For(invocation.Output));
            VisitFiles(walk, rules, haystack =>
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
        }
        catch (IOException)
        {
            // As in a search, the reader of a pipe has seen enough.
        }
    }

    private void VisitFiles(WalkSettings walk, EntryRules rules, Func<Haystack, bool> visit)
    {
        List<Haystack>? collected = HaystackSort.NeedsEveryFile(settings.Sort) ? [] : null;
        IgnoreErrorReport report = new(messages, environment.IsWindows);
        WalkedIgnoreRules ignoreRules = new(IgnoreSettings.From(settings, environment), environment, report, walk.Paths.IsImplicit ? SearchPaths.WorkingDirectoryPath : string.Empty);
        WalkedFileFilter filter = new(
            settings.Follow,
            settings.MaxFilesize,
            settings.RunMode == RipgrepRunMode.Search ? environment.FindOutputFile(invocation) : null,
            path => environment.Disk.Follow(path).Identity,
            environment.IsRegularFile);
        new HaystackWalk(walk, rules, ignoreRules, filter, environment, messages, haystack =>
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

    // The error names the option as the user wrote it.
    private string EncodingFlag() =>
        invocation.Arguments.Any(argument => argument.StartsWith("--encoding", StringComparison.Ordinal)) ? "--encoding" : "-E";

    /// <summary>What a search is made of.</summary>
    /// <param name="Patterns">The patterns.</param>
    /// <param name="Inputs">How files are read.</param>
    /// <param name="Output">What is printed.</param>
    private sealed record SearchParts(IReadOnlyList<string> Patterns, InputSettings Inputs, OutputSettings Output);
}

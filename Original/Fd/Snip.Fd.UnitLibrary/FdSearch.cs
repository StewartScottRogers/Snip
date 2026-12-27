using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using Snip.Command.Abstractions;
using Snip.Fd.Exec;
using Snip.Fd.Filters;
using Snip.Fd.Options;
using Snip.Fd.Output;
using Snip.Globset;
using Snip.Ignore;
using Snip.Output;
using Snip.ProgramStart;
using Snip.RustRegex;
using Snip.StandardStreams;
using Snip.UserSettings;
using Snip.Walk;

namespace Snip.Fd;

/// <summary>
/// Runs one parsed fd search: checks any <c>--exec</c> or <c>--exec-batch</c> commands and the search paths,
/// walks them, filters each entry, and prints the matches or runs the commands on them.
/// </summary>
/// <param name="walkFileSystem">Where to walk.</param>
/// <param name="ignoreFileSystem">Where to read ignore files.</param>
/// <param name="globalIgnoreFiles">Finds the user's own ignore files.</param>
/// <param name="inspector">Reads what the type and time filters need to know about an entry.</param>
/// <param name="clock">The clock a duration given to <c>--changed-within</c> or <c>--changed-before</c> counts back from.</param>
/// <param name="readEnvironmentVariable">Reads an environment variable (<c>NO_COLOR</c>, <c>LS_COLORS</c>, <c>MSYSTEM</c>), or <see langword="null"/> when it is not set.</param>
/// <param name="outputIsTerminal">Returns whether standard output is an interactive terminal.</param>
/// <param name="createLauncher">
/// Creates the launcher that runs each command, given the streams its standard output and error go to and whether each
/// command's output is written whole when it ends, and the directory each command starts in, <see langword="null"/> for the process's own.
/// A <see langword="null"/> stream means that the command is given this process's own.
/// </param>
/// <param name="colourStatusReader">Reads what the result colours need of an entry; null for the platform's own.</param>
/// <param name="programs">The system to find <c>-l</c>'s <c>ls</c> on; null for this process's.</param>
/// <param name="readHostName">Reads the host name a <c>--hyperlink</c> address holds; null for what fd reads.</param>
/// <param name="tryHandToProgram">
/// Returns whether a command can be given the process's own terminal under a writer; null for <see cref="ProcessStandardStreams.TryHandToProgram"/>.
/// </param>
internal sealed class FdSearch(
    IWalkFileSystem walkFileSystem,
    IIgnoreFileSystem ignoreFileSystem,
    FdGlobalIgnoreFiles globalIgnoreFiles,
    FdEntryInspector inspector,
    TimeProvider clock,
    Func<string, string?> readEnvironmentVariable,
    Func<bool> outputIsTerminal,
    Func<Stream?, Stream?, bool, string?, IFdCommandLauncher> createLauncher,
    IFdFileStatusReader? colourStatusReader = null,
    ProgramFileSystem? programs = null,
    Func<string>? readHostName = null,
    Func<TextWriter, bool>? tryHandToProgram = null)
{
    /// <summary>fd's exit code for an error that stops the search.</summary>
    internal const int ErrorExitCode = 1;

    /// <summary>fd's exit code for an <c>--exec</c> or <c>--exec-batch</c> command it cannot build.</summary>
    internal const int TemplateErrorExitCode = 2;

    /// <summary>The environment variable fd reads its colours from.</summary>
    internal const string LsColorsVariable = "LS_COLORS";

    private readonly IFdFileStatusReader statusReader = colourStatusReader ?? FdWalkedEntryForColour.StatusReaderForCurrentPlatform;

    private readonly ProgramFileSystem programFiles = programs ?? FdPathFiles.Programs;

    private readonly Func<string> hostName = readHostName ?? FdHostName.Read;

    private readonly Func<TextWriter, bool> handsToProgram = OrAskTheProcess(tryHandToProgram);

    // A method, so that the constructor stays within the complexity the build allows.
    private static Func<TextWriter, bool> OrAskTheProcess(Func<TextWriter, bool>? tryHandToProgram) =>
        tryHandToProgram ?? ProcessStandardStreams.TryHandToProgram;

    /// <summary>Creates a search whose commands run as real child processes, reading the process's own environment and console.</summary>
    /// <param name="walkFileSystem">Where to walk.</param>
    /// <param name="ignoreFileSystem">Where to read ignore files.</param>
    /// <param name="globalIgnoreFiles">Finds the user's own ignore files.</param>
    /// <param name="inspector">Reads what the type and time filters need to know about an entry.</param>
    /// <param name="clock">The clock time filters count back from.</param>
    public FdSearch(IWalkFileSystem walkFileSystem, IIgnoreFileSystem ignoreFileSystem, FdGlobalIgnoreFiles globalIgnoreFiles, FdEntryInspector inspector, TimeProvider clock)
        : this(walkFileSystem, ignoreFileSystem, globalIgnoreFiles, inspector, clock, UserSettingsGate.ReadVariable, StandardOutputIsTerminal, LaunchProcesses)
    {
    }

    /// <summary>Returns whether the process's standard output is an interactive terminal (not redirected to a file or pipe).</summary>
    /// <returns><see langword="true"/> when standard output is not redirected.</returns>
    internal static bool StandardOutputIsTerminal() => !Console.IsOutputRedirected;

    /// <summary>Creates a launcher that starts each command as a real child process (ADR-0025).</summary>
    /// <param name="output">Where each command's standard output goes; <see langword="null"/> to give it this process's own.</param>
    /// <param name="error">Where each command's standard error goes; <see langword="null"/> to give it this process's own.</param>
    /// <param name="writeEachCommandWhole">Whether each command's output is held until it ends.</param>
    /// <param name="childDirectory">The full path each command starts in, or <see langword="null"/> for the process's working directory.</param>
    /// <returns>The launcher.</returns>
    internal static IFdCommandLauncher LaunchProcesses(Stream? output, Stream? error, bool writeEachCommandWhole, string? childDirectory) =>
        new ProcessCommandLauncher(output, error, writeEachCommandWhole, FdPathFiles.Programs, childDirectory);

    /// <summary>Runs the search.</summary>
    /// <param name="options">The parsed command line.</param>
    /// <param name="workingDirectory">The full path relative search paths start from, but for those of a search with <c>--base-directory</c>.</param>
    /// <param name="invocation">Where results and errors go.</param>
    /// <returns>
    /// fd's exit code: 0 whether or not anything matched, 1 for an error or a command that failed,
    /// 2 for a command that cannot be built. With <c>-q</c>, 1 also when nothing matched.
    /// </returns>
    public async Task<int> RunAsync(FdOptions options, string workingDirectory, SnipInvocation invocation)
    {
        // fd builds the commands first, then goes to the base directory, then checks the search paths, then whether a pattern is a path, then the path separator, then the time options, then the patterns.
        IReadOnlyList<FdCommandTemplate> commands;
        try
        {
            commands = BuildCommands(options);
        }
        catch (FdExecTemplateException exception)
        {
            invocation.Error.Write($"error: {exception.Message}\n\nUsage: fd [OPTIONS] [pattern] [path]...\n\nFor more information, try '--help'.\n");
            return TemplateErrorExitCode;
        }

        bool runsCommands = commands.Count > 0 || options.ListDetails;
        string? directory = options.BaseDirectory is string given ? EnterBaseDirectory(given, workingDirectory, runsCommands, invocation.Error) : workingDirectory;
        return directory is null
            ? ErrorExitCode
            : await CheckAndSearchAsync(options, commands, directory, invocation).ConfigureAwait(false);
    }

    /// <summary>Gives the directory <c>--base-directory</c> makes the working one, or writes why there is none and gives <see langword="null"/>.</summary>
    private static string? EnterBaseDirectory(string given, string workingDirectory, bool runsCommands, TextWriter error)
    {
        string? directory = FdBaseDirectory.Enter(given, workingDirectory, runsCommands, OperatingSystem.IsWindows(), FdPathFiles.MaySearch, out string? refusal);
        error.Write(refusal);
        return directory;
    }

    // In fd's order: that there is a search path, then that the pattern is no path, then the path separator.
    private static string? DescribeRefusalBeforeTheFilter(FdOptions options, List<string> roots, string workingDirectory, string? separator) =>
        roots.Count == 0
            ? "[fd error]: No valid search paths given.\n"
            : FdPatternRefusals.DescribePath(options, workingDirectory, OperatingSystem.IsWindows()) ?? FdPathSeparator.DescribeRefusal(separator, OperatingSystem.IsWindows());

    /// <summary>Checks the search paths and the rest of the command line, in fd's order, and then searches.</summary>
    private async Task<int> CheckAndSearchAsync(FdOptions options, IReadOnlyList<FdCommandTemplate> commands, string workingDirectory, SnipInvocation invocation)
    {
        List<string> roots = FdSearchRoots.Resolve(options, workingDirectory, invocation.Error);
        string? separator = FdPathSeparator.Choose(options.PathSeparator, readEnvironmentVariable, OperatingSystem.IsWindows());
        if (DescribeRefusalBeforeTheFilter(options, roots, workingDirectory, separator) is string refusal)
        {
            invocation.Error.Write(refusal);
            return ErrorExitCode;
        }

        if (BuildFilter(options, invocation.Error, out FdListCommand? list) is not EntryFilter filter)
        {
            return ErrorExitCode;
        }

        if (FdEntryExclusions.Read(options, roots[0], FdPathFiles.LeadsSomewhere, OperatingSystem.IsWindows(), out string? excludeRefusal) is not FdEntryExclusions exclusions)
        {
            invocation.Error.Write(excludeRefusal);
            return ErrorExitCode;
        }

        return await SearchAsync(options, roots, CommandsToRun(commands, list), list, separator, filter, exclusions, workingDirectory, invocation).ConfigureAwait(false);
    }

    private const string MissingListProgramError = "[fd error]: 'fd --list-details' is not supported on Windows unless GNU 'ls' is installed.\n";

    // -l stands for an --exec-batch of its own, beside which fd takes no other.
    private static IReadOnlyList<FdCommandTemplate> CommandsToRun(IReadOnlyList<FdCommandTemplate> commands, FdListCommand? list) =>
        list is null ? commands : [list.Template];

    /// <summary>Builds the entry filter and, for <c>-l</c>, the command that lists, or writes why the search cannot start and gives <see langword="null"/>.</summary>
    private EntryFilter? BuildFilter(FdOptions options, TextWriter error, out FdListCommand? list)
    {
        FdListCommand? found = null;
        EntryFilter? filter = null;
        string? refusal = null;
        try
        {
            filter = FdFilterBuilder.Build(options, clock, OperatingSystem.IsWindows(), () => found = FindListCommand(options));
        }
        catch (FormatException exception)
        {
            refusal = DescribeError(exception);
        }

        // fd looks for ls before it reads the patterns, so a missing ls is reported instead of a bad pattern.
        refusal = IsMissingOnWindows(found) ? MissingListProgramError : refusal;
        error.Write(refusal);
        list = found;
        return refusal is null ? filter : null;
    }

    private FdListCommand? FindListCommand(FdOptions options) =>
        options.ListDetails ? FdListCommand.For(programFiles, OperatingSystem.IsMacOS(), IsColoured(options.Color)) : null;

    // Elsewhere fd takes ls to be there, and says it was not found only when there is something to list.
    private bool IsMissingOnWindows(FdListCommand? list) => programFiles.IsWindows && list is { IsFound: false };

    private bool IsColoured(ColorChoice choice) => new ColorDecision(ReadVariableUnlessEmpty, outputIsTerminal).UseColor(choice);

    /// <summary>Walks the roots and prints what passes, or runs the commands on it, once the command line has passed every check.</summary>
    private async Task<int> SearchAsync(
        FdOptions options,
        IReadOnlyList<string> roots,
        IReadOnlyList<FdCommandTemplate> commands,
        FdListCommand? list,
        string? separator,
        EntryFilter filter,
        FdEntryExclusions exclusions,
        string workingDirectory,
        SnipInvocation invocation)
    {
        bool runsCommands = commands.Count > 0;
        FdOutputSettings settings = SettingsFrom(options, separator, runsCommands);
        ConcurrentQueue<string> matches = new();
        FdEntryReads reads = new(filter.Times.Count > 0, options.Follow, options.FullPath, workingDirectory);
        WalkOptions walk = FdWalkOptions.From(options, globalIgnoreFiles, workingDirectory);
        FdNamedFilesReadOnce ignoreFiles = new(ignoreFileSystem);
        ReportIgnoreFileProblems(walk.Ignore!.ExplicitIgnoreFiles, options.IgnoreFiles.Count, ignoreFiles, workingDirectory, invocation.Error);
        Action<WalkProblem> reportProblem = ChooseProblemReport(options, invocation.Error);
        FdEntryInspector searchInspector = inspector.ForOneSearch();
        Func<Action<WalkEntry, WalkEntry>, FdResultVisitor> createVisitor = reportMatch => new(
            filter, searchInspector, reads, FdWalkOptions.MinimumResultDepth(options), reportMatch, reportProblem)
        {
            Exclusions = exclusions,
            Prune = options.Prune,
            ResultLimit = options.ResultLimit,
        };
        FdResultVisitor visitor = createVisitor(runsCommands
            ? (entry, _) => matches.Enqueue(PathForCommands(entry.Path, settings))
            : ChooseReportOfAMatch(options, settings, workingDirectory, invocation.Output));
        DirectoryWalker walker = new(walk, walkFileSystem, ignoreFiles);
        await WalkEachRootAsync(walker, roots, workingDirectory, visitor, exclusions, invocation.Cancellation).ConfigureAwait(false);
        return runsCommands
            ? await RunCommandsAsync(options, commands, list, [.. matches], separator, options.BaseDirectory is null ? null : workingDirectory, invocation).ConfigureAwait(false)
            : ExitCodeOfAPrintingSearch(options.Quiet, visitor.ResultCount);
    }

    private Action<WalkEntry, WalkEntry> ChooseReportOfAMatch(FdOptions options, FdOutputSettings settings, string workingDirectory, TextWriter output) =>
        options.Quiet ? (_, _) => { }
    : CreatePrinter(options.Color, settings, ChooseHyperlink(options, workingDirectory), output);

    // auto links the results where they are coloured, --format's too.
    private FdHyperlink? ChooseHyperlink(FdOptions options, string workingDirectory) =>
        options.Hyperlink == FdWhen.Always || (options.Hyperlink == FdWhen.Auto && IsColoured(options.Color))
            ? new FdHyperlink(workingDirectory, hostName(), OperatingSystem.IsWindows())
            : null;

    // Only -q makes finding nothing an error.
    private static int ExitCodeOfAPrintingSearch(bool quiet, ulong resultCount) => quiet && resultCount == 0 ? ErrorExitCode : 0;

    /// <summary>
    /// Walks the roots one after the other, each from where <see cref="FdWalkedRoot"/> says and shown as given, but for a root that
    /// <c>--ignore-contain</c> leaves out, and none once the visitor has enough results.
    /// </summary>
    private static async Task WalkEachRootAsync(
        DirectoryWalker walker, IReadOnlyList<string> roots, string workingDirectory, FdResultVisitor visitor, FdEntryExclusions exclusions, CancellationToken cancellation)
    {
        foreach (string root in roots)
        {
            visitor.Root = FdWalkedRoot.Of(root, workingDirectory, OperatingSystem.IsWindows(), FdPathFiles.RealUnixPath);
            if (!visitor.HasEnough && !exclusions.HoldsMarker(Path.Combine(workingDirectory, visitor.Root.Walked)))
            {
                await walker.WalkAsync([visitor.Root.Walked], workingDirectory, visitor, cancellation).ConfigureAwait(false);
            }
        }
    }

    /// <summary>
    /// Writes what is wrong with fd's own global ignore file and then with each <c>--ignore-file</c>, once, before the walk, as fd
    /// does; the walk's own reports of them are dropped. Of a <c>--ignore-file</c> fd says only that it cannot be read, not that a line of it is wrong.
    /// </summary>
    /// <param name="files">fd's own file when it is read, then the <c>--ignore-file</c> files.</param>
    /// <param name="named">How many of them <c>--ignore-file</c> named.</param>
    /// <param name="ignoreFiles">Where they are read.</param>
    /// <param name="workingDirectory">The full path relative paths start from.</param>
    /// <param name="error">Where the lines go.</param>
    private static void ReportIgnoreFileProblems(IReadOnlyList<string> files, int named, IIgnoreFileSystem ignoreFiles, string workingDirectory, TextWriter error)
    {
        bool isWindows = OperatingSystem.IsWindows();
        for (int index = 0; index < files.Count; index++)
        {
            IgnoreOptions onlyThis = new()
            {
                UseDotIgnore = false,
                UseGitIgnore = false,
                UseGitExclude = false,
                ExplicitIgnoreFiles = [files[index]],
                BackslashIsSeparatorBesideDoubleStar = isWindows,
            };
            IReadOnlyList<IgnoreFileError> problems = IgnoreDirectory.OpenRoot(onlyThis, ignoreFiles, workingDirectory, workingDirectory).Errors;
            error.Write(index < files.Count - named
                ? FdGlobalIgnoreErrorText.Line(problems, isWindows)
                : FdCustomIgnoreErrorText.Line(problems, isWindows, workingDirectory));
        }
    }

    /// <summary>Writes each problem as fd does when <c>--show-errors</c> is given, and drops it otherwise.</summary>
    private static Action<WalkProblem> ChooseProblemReport(FdOptions options, TextWriter error) =>
        options.ShowErrors ? problem => error.Write(FdWalkErrorText.Line(problem, OperatingSystem.IsWindows())) : _ => { };

    private FdOutputSettings SettingsFrom(FdOptions options, string? separator, bool runsCommands) => new(
        Path.DirectorySeparatorChar,
        separator,
        options.NullSeparator,
        StripsCurrentDirectory(options, runsCommands),
        options.Format is null ? null : FdFormatTemplate.Parse(options.Format))
    {
        EscapesInvisibleCharacters = outputIsTerminal(),
    };

    private static string PathForCommands(string path, FdOutputSettings settings) =>
        settings.StripCurrentDirectoryPrefix ? FdPathText.StripCurrentDirectory(path, settings.NativeSeparator) : path;

    /// <summary>Whether results lose their leading <c>./</c>: never with a search path, else as <c>--strip-cwd-prefix</c> says.</summary>
    private static bool StripsCurrentDirectory(FdOptions options, bool runsCommands) => options.SearchPaths.Count == 0 && options.StripCwdPrefix switch
    {
        FdWhen.Always => true,
        FdWhen.Never => false,
        _ => !options.NullSeparator && !runsCommands,
    };

    /// <summary>
    /// Prints each match, coloured when <c>--color</c>, <c>NO_COLOR</c> and the terminal call for it; what
    /// <c>--format</c> prints never is.
    /// </summary>
    private Action<WalkEntry, WalkEntry> CreatePrinter(ColorChoice color, FdOutputSettings settings, FdHyperlink? hyperlink, TextWriter output)
    {
        FdColourTable? colours = settings.Format is null ? ChooseColours(color) : null;
        FdResultFormatter formatter = new(settings, colours);
        bool writesBytes = WritesBytes(settings, colours is not null);

        // Only a coloured result has anything more read about it.
        return Print;

        void Print(WalkEntry entry, WalkEntry read)
        {
            string path = writesBytes ? entry.Path : FdShownPath.Of(entry.Path, OperatingSystem.IsWindows());
            string? style = colours?.StyleFor(new FdWalkedEntryForColour(read, statusReader, walkFileSystem));
            PathBytesOutput.Write(output, formatter.FormatResult(path, entry.IsDirectory, style, hyperlink?.UrlFor(entry.Path)));
        }
    }

    /// <summary>
    /// Whether fd writes a path's own bytes, those that are not UTF-8 too: only where it is not a terminal, without colour, and, unless a
    /// <c>--format</c> says what to print, without another path separator. Otherwise it writes U+FFFD for them (measured, ADR-0454).
    /// </summary>
    /// <param name="settings">How results are printed.</param>
    /// <param name="isColoured">Whether they are coloured.</param>
    internal static bool WritesBytes(FdOutputSettings settings, bool isColoured) =>
        !settings.EscapesInvisibleCharacters && !isColoured && (settings.PathSeparator is null || settings.Format is not null);

    /// <summary>
    /// The colours results are printed in: fd's table from <c>LS_COLORS</c>, or its defaults when that is
    /// not set, when <c>--color</c>, <c>NO_COLOR</c> and the terminal call for colour; otherwise none.
    /// </summary>
    private FdColourTable? ChooseColours(ColorChoice choice) =>
        IsColoured(choice)
            ? FdColourTable.FromLsColors(readEnvironmentVariable(LsColorsVariable))
            : null;

    /// <summary>Reads a variable as fd reads <c>NO_COLOR</c>, which does nothing when it is set to an empty value.</summary>
    private string? ReadVariableUnlessEmpty(string name) => readEnvironmentVariable(name) is { Length: > 0 } value ? value : null;

    /// <summary>The <c>--exec</c> commands, or else the <c>--exec-batch</c> ones (the parser refuses both together, as fd does).</summary>
    private static IReadOnlyList<FdCommandTemplate> BuildCommands(FdOptions options) =>
        options.ExecCommands.Count > 0
            ? [.. options.ExecCommands.Select(FdCommandTemplate.ForEachResult)]
            : [.. options.ExecBatchCommands.Select(FdCommandTemplate.ForBatch)];

    private async Task<int> RunCommandsAsync(FdOptions options, IReadOnlyList<FdCommandTemplate> commands, FdListCommand? list, IReadOnlyList<string> paths, string? separator, string? childDirectory, SnipInvocation invocation)
    {
        // One lock for the launcher's and the runner's writes to standard error.
        TextWriter error = TextWriter.Synchronized(invocation.Error);
        FdPlaceholderExpander expander = new(FdPathSyntax.Current, separator);
        if (options.ExecCommands.Count > 0)
        {
            int threads = (int)Math.Min(options.Threads ?? (ulong)Environment.ProcessorCount, int.MaxValue);
            FdExecRunner runner = new(CreateLauncherFor(invocation, error, threads > 1, childDirectory), expander, error);
            return await runner.RunForEachResultAsync(commands, paths, threads, invocation.Cancellation).ConfigureAwait(false);
        }

        IFdCommandLauncher launcher = CreateLauncherFor(invocation, error, false, childDirectory);
        FdExecRunner batchRunner = new(list?.Through(launcher) ?? launcher, expander, error);
        int batchSize = (int)Math.Min(options.BatchSize, int.MaxValue);
        return await batchRunner.RunBatchesAsync(commands, paths, batchSize, invocation.Cancellation).ConfigureAwait(false);
    }

    /// <summary>
    /// Creates the launcher of one run's commands. As under fd (ADR-0506), a command that is not written whole is given the process's
    /// terminal where its standard output or error is one. Otherwise its output goes through a pipe, and reaches the process's streams
    /// byte for byte and any other writer as text (ADR-0474).
    /// </summary>
    /// <param name="invocation">The run, whose writers say which streams of the process there are.</param>
    /// <param name="error">The run's standard error behind the lock its other writers share.</param>
    /// <param name="writeEachCommandWhole">Whether each command's output is held until it ends.</param>
    /// <param name="childDirectory">The full path each command starts in, or <see langword="null"/> for the process's working directory.</param>
    private IFdCommandLauncher CreateLauncherFor(SnipInvocation invocation, TextWriter error, bool writeEachCommandWhole, string? childDirectory) => createLauncher(
        StreamForCommands(invocation.Output, invocation.Output, writeEachCommandWhole),
        StreamForCommands(invocation.Error, error, writeEachCommandWhole),
        writeEachCommandWhole,
        childDirectory);

    // Null where the command is given the process's own stream under the run's writer.
    private TextWriterByteStream? StreamForCommands(TextWriter own, TextWriter written, bool writeEachCommandWhole) =>
        !writeEachCommandWhole && handsToProgram(own) ? null : new TextWriterByteStream(written, ProcessStandardStreams.FindStreamOf(own));

    /// <summary>
    /// fd's text for an invalid time value or pattern: the regex crate's own for a regex error it maps,
    /// whether the translation to .NET's syntax or .NET itself found it, globset's own for a glob, else <c>[fd error]: </c> and the message.
    /// </summary>
    private static string DescribeError(FormatException exception) =>
        (exception is NamePatternException invalid ? DescribePatternError(invalid) : null) ?? $"[fd error]: {exception.Message}\n";

    private static string? DescribePatternError(NamePatternException invalid) => invalid.InnerException switch
    {
        RegexSyntaxException syntax => FdRegexErrorText.Describe(invalid.Pattern, syntax),
        RegexEngineException engine => FdRegexErrorText.Describe(invalid.Pattern, engine.ParseError, engine.PatternOffset),
        RegexSizeException size => FdRegexErrorText.Describe(size),
        GlobSyntaxException glob => $"[fd error]: {FdGlobErrorText.Describe(invalid.Pattern, glob)}\n",
        _ => null,
    };
}

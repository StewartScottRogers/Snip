using System.Text;
using Snip.Command.Abstractions;
using Snip.Gdu.Analysis;
using Snip.Gdu.Options;
using Snip.Gdu.Report.Devices;
using Snip.Gdu.Report.Json;
using Snip.Gdu.Report.Text;
using Snip.Gdu.Report.Text.Colour;
using Snip.Gdu.Scanner;
using Snip.Gdu.Scanner.Archives;
using Snip.Gdu.Scanner.Filters;
using Snip.Gdu.Storage;
using Snip.Gdu.Tui.Loading;
using Snip.StandardStreams;

namespace Snip.Gdu;

/// <summary>
/// gdu 6.0.0's root command (<c>runE</c> and <c>App.Run</c>): the config files and the command line, the help
/// and version, the checks of the roots and options, then the terminal UI (<see cref="GduTuiRun"/>), or a listing or JSON
/// export of a scan, which <c>--db</c> stores (<see cref="ScanDatabase"/>) and <c>--read-from-storage</c> loads, a
/// listing of an imported JSON export, or the mounted disks (<c>--show-disks</c>).
/// </summary>
/// <param name="command">The command, named by a not-yet-ported answer.</param>
/// <param name="environment">The machine.</param>
/// <param name="invocation">The run's arguments and streams.</param>
internal sealed class GduDiskRun(ISnipCommand command, GduEnvironment environment, SnipInvocation invocation)
{
    /// <summary>gdu's <c>--version</c>, as the pinned release prints it.</summary>
    public const string VersionText = "Version:\t v6.0.0\nBuilt time:\t Mon Dec  7 09:09:20 PM UTC 2026\nBuilt user:\t runner\n";

    // How many characters of a listing are held before they are written, always up to the end of a line.
    private const int LengthWrittenAtOnce = 16 * 1024;

    /// <summary>The name <c>-o</c> has for standard output.</summary>
    public const string StandardOutputName = "-";

    // The run's log, once the options that name it are parsed.
    private GduLogFile log = GduLogFile.NotWritten(new GduOptions(), environment);

    // Null for a run that shows none.
    private GduProgressLine? progress;

    private bool Windows => environment.ScanFiles.IsWindows;

    /// <summary>Runs gdu's root command over <paramref name="arguments"/>.</summary>
    /// <param name="arguments">The arguments after <c>snip disk</c>.</param>
    /// <returns>gdu's exit code, or 2 for an option refused or not yet ported.</returns>
    public int Run(IReadOnlyList<string> arguments)
    {
        if (GduUnreachableFiles.RefusalOfCommandLine(arguments, environment) is string unreachable)
        {
            return Refuse(unreachable);
        }

        GduCommandLineResult parsed = GduCommandLine.Parse(arguments, environment.ConfigFiles);
        if (parsed.Options is not GduOptions options)
        {
            return GduExit.Failure(environment, invocation, parsed.Error!);
        }

        options = WithPathsByTheirBytes(options, arguments);
        if (options.Help)
        {
            return Print(GduHelpTexts.Root(environment.ProcessorCount));
        }

        if (GduRefusedOptions.AtStart(options) is string refused)
        {
            return GduRefusedOptions.Report(refused, invocation);
        }

        return RunWithFilesInReach(options, parsed);
    }

    // A config file can name a relative file too.
    private int RunWithFilesInReach(GduOptions options, GduCommandLineResult parsed)
    {
        if (GduUnreachableFiles.Refusal(options, environment) is string unreachable)
        {
            return Refuse(unreachable);
        }

        if (options.WriteConfig)
        {
            options = WithConfigFileNamed(options);
            if (GduConfigWriter.Write(options.ConfigFile, parsed.FormatConfigFile(options), Windows) is string failure)
            {
                return GduExit.Failure(environment, invocation, failure);
            }
        }

        return RunLogged(options, parsed);
    }

    /// <summary>
    /// gdu's <c>ShouldRunInNonInteractiveMode</c>: <c>-n</c>, or an option that only makes sense
    /// without the terminal UI, or (without <c>--interactive</c>) output that is not a terminal.
    /// </summary>
    /// <param name="options">The parsed options.</param>
    /// <param name="outputIsTerminal">Whether standard output is a terminal.</param>
    internal static bool RunsNonInteractively(GduOptions options, bool outputIsTerminal)
    {
        return options.NonInteractive || NeedsNoTerminal(options) || (!options.Interactive && !outputIsTerminal);
    }

    private static bool NeedsNoTerminal(GduOptions options) =>
        options.Version || options.OutputFile.Length > 0 || options.NoPrefix || options.NoProgress || options.Summarize || options.Top > 0;

    private int Refuse(string line)
    {
        invocation.Error.WriteLine(line);
        return SnipExitCodes.UsageError;
    }

    // Only what the scan reads by its bytes: .NET opens the files that the other options name, and would reach another one (ADR-0423).
    private GduOptions WithPathsByTheirBytes(GduOptions options, IReadOnlyList<string> arguments)
    {
        IReadOnlyList<string> byBytes = environment.KeepArgumentBytes(arguments);
        return ReferenceEquals(byBytes, arguments) || GduCommandLine.Parse(byBytes, environment.ConfigFiles).Options is not GduOptions parsed
            ? options
            : options with { Paths = parsed.Paths, IgnoreDirs = parsed.IgnoreDirs };
    }

    // gdu falls back to its default file for --config-file= too, and to no name at all without a home directory.
    private GduOptions WithConfigFileNamed(GduOptions options) =>
        options.ConfigFile.Length > 0 ? options : options with { ConfigFile = GduCommandLine.FindDefaultConfigFile(environment.ConfigFiles, out _) };

    private int RunLogged(GduOptions options, GduCommandLineResult parsed)
    {
        using GduLogFile? opened = GduLogFile.Open(options, environment, invocation, out string? error);
        if (opened is null)
        {
            return GduExit.Failure(environment, invocation, "opening log file: " + error);
        }

        log = opened;
        log.ConfigFilesRead(parsed);
        environment.WriteErrorLines(invocation, parsed.ConfigMessages);

        return RunConfigured(options);
    }

    private int RunConfigured(GduOptions options)
    {
        log.CoresLimited();
        bool inTerminalUi = !RunsNonInteractively(options, environment.OutputIsTerminal(invocation));
        return options.Version ? Print(VersionText) : RunChecked(options, inTerminalUi);
    }

    private int RunChecked(GduOptions options, bool inTerminalUi)
    {
        log.OptionsParsed();
        IReadOnlyList<string> paths = options.Paths.Count > 0 ? options.Paths : ["."];
        List<string> roots;
        try
        {
            roots = [.. paths.Select(environment.ScanFiles.GetFullPath).Distinct(StringComparer.Ordinal)];
        }
        catch (AbsolutePathException failure)
        {
            return GduExit.Failure(environment, invocation, failure.Message);
        }

        string? error = NestedRootError(roots) ?? ValidationError(options, roots.Count);
        if (error is not null)
        {
            return GduExit.Failure(environment, invocation, error);
        }

        if (GduRefusedOptions.BeforeTheScan(options) is string refused)
        {
            return GduRefusedOptions.Report(refused, invocation);
        }

        return GduUnportedOptions.StopsTheRun(options) ? NotYetPorted.Report(command, invocation) : RunSettled(options, paths, roots, inTerminalUi);
    }

    // gdu checks that the database is there after the options that need others, and before how many roots there are.
    private string? ValidationError(GduOptions options, int rootCount) =>
        GduOptionsValidator.Validate(options, 1)
        ?? (options.ReadFromStorage ? ScanDatabase.MissingError(options.Db, Windows) : null)
        ?? GduOptionsValidator.Validate(options, rootCount);

    // gdu's resolvePaths: a root inside another would be counted twice.
    private string? NestedRootError(List<string> roots)
    {
        foreach (string outer in roots)
        {
            string? inner = roots.Find(root => ScanRoots.IsNested(root, outer, environment.ScanFiles.DirectorySeparator));
            if (inner is not null)
            {
                return GoErrorText.NestedRoot(inner, outer);
            }
        }

        return null;
    }

    private int RunSettled(GduOptions options, IReadOnlyList<string> paths, List<string> roots, bool inTerminalUi)
    {
        if (!JsonExportAttributes.TryParse(options.OutputAttrs, out JsonExportAttributes? attributes, out string? error))
        {
            return GduExit.Failure(environment, invocation, error!);
        }

        IReadOnlyList<string> mountPoints = log.MountPointsIgnored(roots);
        GduScanFilters filters;
        try
        {
            filters = GduScanFilters.Build(options, roots, environment);
        }
        catch (ScanFilterException failure)
        {
            return GduExit.Failure(environment, invocation, failure.Message);
        }

        log.SettingsResolved(new GduRunFacts(inTerminalUi, environment.OutputIsTerminal(invocation), filters.IgnoresByPattern, mountPoints));
        if (PrepareDatabase(options, out ScanDatabase? database) is string refusal)
        {
            return GduExit.Failure(environment, invocation, refusal);
        }

        GduTuiRun? terminalUi = inTerminalUi ? NewTerminalUi(options, filters, database, roots) : null;
        return options.ShowDisks
            ? terminalUi?.ShowDisks() ?? ListDisks(options)
            : RunAnalysis(options, attributes!, filters, database, paths, roots, terminalUi);
    }

    private GduTuiRun NewTerminalUi(GduOptions options, GduScanFilters filters, ScanDatabase? database, IReadOnlyList<string> roots) => new(
        environment,
        invocation,
        options,
        NewScansOf(options, filters, database, () => []),
        (disk, listed) => NewScansOfDisk(options, filters, database, roots, disk, listed),
        database);

    private int RunAnalysis(
        GduOptions options,
        JsonExportAttributes attributes,
        GduScanFilters filters,
        ScanDatabase? database,
        IReadOnlyList<string> paths,
        List<string> roots,
        GduTuiRun? terminalUi)
    {
        if (terminalUi is null)
        {
            progress = GduProgressLine.Choose(options, environment, invocation, ProgressTextOptions(options));
        }

        if (options.InputFile.Length > 0)
        {
            return Import(options, terminalUi);
        }

        if (terminalUi is not null)
        {
            log.AnalysisStarts(roots);
            return options.ReadFromStorage ? terminalUi.BrowseStored(database!.Load(roots[0])) : terminalUi.Scan(paths, roots);
        }

        return options.OutputFile.Length > 0
            ? Export(options, attributes, AnalysisOf(options, database, roots[0], () => ScanAsDirectories(options, filters.All, roots, [], false, invocation.Cancellation)), roots[0], database)
            : List(options, filters, AnalysisOf(options, database, roots[0], () => Scan(options, filters.All, paths, invocation.Cancellation)), roots);
    }

    // The scans of the terminal UI. A database holds one root (gdu's checkMultiPathSupport), and so does an export.
    private Func<IReadOnlyList<string>, ScanTreeLoad> NewScansOf(
        GduOptions options, GduScanFilters filters, ScanDatabase? database, Func<IReadOnlyList<string>> findLeftOutMountPoints, bool leavesOutOtherDevices = false) => scanned =>
    {
        ScanFindings findings = new();
        return new ScanTreeLoad(
            filter => ScanAsDirectories(options, filter, scanned, findLeftOutMountPoints(), leavesOutOtherDevices, CancellationToken.None, findings),
            filters.All,
            scanned,
            database is null ? null : (scan, isStopped) => database.StoreScan(scanned[0], scan, isStopped),
            findings);
    };

    // Every scan of a chosen disk leaves out what was mounted below it when it was chosen, also one of a directory on it. As in gdu, --no-cross
    // adds only what is mounted below the directories given, so a directory of the disk bound to a place on it is scanned.
    private Func<IReadOnlyList<string>, ScanTreeLoad> NewScansOfDisk(
        GduOptions options, GduScanFilters filters, ScanDatabase? database, IReadOnlyList<string> roots, MountedDisk disk, IReadOnlyList<MountedDisk> listed)
    {
        // Found when a scan first asks, beside the UI, as the disk itself is asked for its number.
        Lazy<IReadOnlyList<string>> leftOut = new(() =>
        [
            .. environment.MountedDisks.OtherMountPointsBelow(disk.MountPoint, listed, path => environment.ScanFiles.GetEntry(path)?.Device),
            .. options.NoCross ? ScanRoots.MountPointsBelow(roots, environment.ScanFiles) : [],
        ]);
        return NewScansOf(options with { NoCross = false }, filters, database, () => leftOut.Value, options.NoCross);
    }

    // A run that scans replaces what the database holds.
    private string? PrepareDatabase(GduOptions options, out ScanDatabase? database)
    {
        if (options.Db.Length == 0)
        {
            database = null;
            return null;
        }

        database = new ScanDatabase(options.Db, Windows, environment.ScanFiles.DirectorySeparator);
        return database.Prepare(replace: !options.ReadFromStorage && options.InputFile.Length == 0);
    }

    // Where the tree comes from: a scan, which the database stores when there is one, or the database.
    private Func<ScanOutcome> AnalysisOf(GduOptions options, ScanDatabase? database, string root, Func<ScanOutcome> scan)
    {
        if (database is null)
        {
            return scan;
        }

        return options.ReadFromStorage ? () => database.Load(root) : () => database.StoreScan(ScanRoots.FollowedEntry(root, environment.ScanFiles), scan);
    }

    private int ListDisks(GduOptions options)
    {
        MountedDiskList mounted = environment.MountedDisks.Read(invocation.Cancellation);
        return mounted.Error is null
            ? Print(MountedDiskTableFormatter.Format(mounted.Disks, TextOptions(options), GduTerminalColours.Choose(options, environment, invocation)))
            : GduExit.Failure(environment, invocation, "loading mount points: " + mounted.Error);
    }

    private int Import(GduOptions options, GduTuiRun? terminalUi)
    {
        JsonAnalysisInput input = OpenExport(options.InputFile);
        if (terminalUi is not null)
        {
            return terminalUi.Browse(input);
        }

        JsonImportOutcome imported = progress is not null && input.IsOpened ? progress.ReadExport(input.Read) : input.Read();

        return imported.Root is null ? GduExit.Failure(environment, invocation, imported.ErrorMessage!) : PrintListing(imported.Root, options);
    }

    private JsonAnalysisInput OpenExport(string inputFile) => inputFile == "-"
        ? new JsonAnalysisInput(true, () => JsonAnalysisReader.Read(invocation.Input.ReadToEnd(), Windows))
        : environment.OpenAnalysisFile(inputFile, Windows);

    private int Export(GduOptions options, JsonExportAttributes attributes, Func<ScanOutcome> analysis, string root, ScanDatabase? database)
    {
        if (options.OutputFile == StandardOutputName)
        {
            return ExportThrough(PrintExport, options, attributes, analysis, root);
        }

        GduOutputFile file = environment.NewOutputFile(options.OutputFile);
        return file.CheckWritable() is string error
            ? GduExit.Failure(environment, invocation, error)
            : ExportThrough(export => WriteExport(file, export, options, database), options, attributes, analysis, root);
    }

    private IReadOnlyList<string>? PrintExport(string export)
    {
        invocation.Output.Write(export);
        return null;
    }

    // What writes the export gives the lines of the error that stopped it, or null.
    private int ExportThrough(Func<string, IReadOnlyList<string>?> write, GduOptions options, JsonExportAttributes attributes, Func<ScanOutcome> analysis, string root)
    {
        log.AnalysisStarts([root]);
        if ((ErrorBeforeScan(options, [root]) ?? FileRefusal(options, root)) is string refusal)
        {
            return GduExit.Failure(environment, invocation, refusal);
        }

        ScanOutcome outcome = progress is null || options.ReadFromStorage ? analysis() : progress.ScanForExport(analysis);
        if (outcome.Root is not DiskDirectory directory)
        {
            return GduExit.Failure(environment, invocation, outcome.Error!);
        }

        return WriteShowingProgress(() => write(JsonAnalysisWriter.Write(directory, JsonExportShape.Select(directory, ListingOf(options), invocation.Cancellation), attributes, environment.Clock)));
    }

    private int WriteShowingProgress(Func<IReadOnlyList<string>?> write) =>
        (progress is null ? write() : progress.WriteExport(write)) is { } error ? GduExit.Failure(environment, invocation, error) : GduExit.Success;

    // gdu looks at the roots before it scans, and so before it shows any progress. What a database holds need not be there any more.
    private string? ErrorBeforeScan(GduOptions options, IReadOnlyList<string> roots) =>
        options.ReadFromStorage ? null : ScanRoots.Resolve(roots, environment.ScanFiles).Error;

    // Also a pipe, a socket or a device, which a scan takes for a directory that cannot be read.
    private string? FileRefusal(GduOptions options, string root) =>
        !options.ReadFromStorage && ScanRoots.FollowedEntry(root, environment.ScanFiles) is { IsPipeSocketOrDevice: true } or { Kind: not ScanEntryKind.Directory }
            ? $"scanning dir: exporting a file is not supported: {root}"
            : null;

    private static IReadOnlyList<string>? WriteExport(GduOutputFile file, string export, GduOptions options, ScanDatabase? database)
    {
        using IDisposable? heldDatabase = database?.HoldOpen();
        return file.Write(export) is { } error ? [(options.ReadFromStorage ? "reading stored analysis: " : "scanning dir: ") + error[0], .. error.Skip(1)] : null;
    }

    private int List(GduOptions options, GduScanFilters filters, Func<ScanOutcome> analysis, List<string> roots)
    {
        log.AnalysisStarts(roots);
        if (ErrorBeforeScan(options, roots) is string error)
        {
            return GduExit.Failure(environment, invocation, error);
        }

        // gdu measures a file given as the only root itself, and prints nothing when the time filter leaves it out.
        if (!options.ReadFromStorage && IsFileRootLeftOut(filters, roots))
        {
            return GduExit.Success;
        }

        ScanOutcome outcome = ShowsScanForListing(options, roots) ? progress!.ScanForListing(analysis) : analysis();
        if (outcome.Error is not null)
        {
            return GduExit.Failure(environment, invocation, outcome.Error);
        }

        environment.WriteErrorLines(invocation, outcome.Warnings);

        return PrintListing(outcome.Root!, options);
    }

    private bool IsFileRootLeftOut(GduScanFilters filters, List<string> roots) =>
        OnlyFileRoot(roots) is { } file && !filters.Time.IncludesFile(file);

    // gdu shows no progress for a file given as the only root, or a scan the database holds.
    private bool ShowsScanForListing(GduOptions options, List<string> roots) =>
        progress is not null && !options.ReadFromStorage && OnlyFileRoot(roots) is null;

    private ScanEntry? OnlyFileRoot(List<string> roots) =>
        roots.Count == 1 && ScanRoots.FollowedEntry(roots[0], environment.ScanFiles) is { Kind: not ScanEntryKind.Directory } file ? file : null;

    // For a listing. gdu takes a quicker scan, which opens no archive, for one of nothing but the root's children or its total, but never for an export or its terminal UI.
    private static bool BrowsesArchives(GduOptions options) =>
        options.ArchiveBrowsing && (options.Db.Length > 0 || options.Sequential || options.Top != 0 || options.Depth != 0);

    // ISnipCommand.Run is synchronous; a scan awaits only its own work, so waiting for it here cannot deadlock.
    private ScanOutcome Scan(GduOptions options, IScanFilter filter, IReadOnlyList<string> paths, CancellationToken cancellationToken) =>
        NewScanner(options, filter, BrowsesArchives(options), []).ScanAsync(paths, cancellationToken).GetAwaiter().GetResult();

    // For the terminal UI and an export, whose roots are checked by then. What the UI scans again may be gone.
    private ScanOutcome ScanAsDirectories(
        GduOptions options,
        IScanFilter filter,
        IReadOnlyList<string> fullPaths,
        IReadOnlyList<string> leftOutMountPoints,
        bool leavesOutOtherDevices,
        CancellationToken cancellationToken,
        ScanFindings? findings = null) =>
        NewScanner(options, filter, options.ArchiveBrowsing, leftOutMountPoints, leavesOutOtherDevices, findings).ScanAsDirectoriesAsync(fullPaths, cancellationToken).GetAwaiter().GetResult();

    private DirectoryScanner NewScanner(
        GduOptions options, IScanFilter filter, bool browsesArchives, IReadOnlyList<string> leftOutMountPoints, bool leavesOutOtherDevices = false, ScanFindings? findings = null)
    {
        ScanOptions scanOptions = new()
        {
            Sequential = options.Sequential,
            MaxCores = (int)Math.Clamp(options.MaxCores, int.MinValue, int.MaxValue),
            NoCross = options.NoCross,
            LeftOutMountPoints = leftOutMountPoints,
            LeaveOutOtherDevices = leavesOutOtherDevices,
            FollowSymlinks = options.FollowSymlinks,
            ShowAnnexedSize = options.ShowAnnexedSize,
            SharedUsageMeter = options.ExclusiveSize ? environment.NewSharedUsageMeter() : null,
            BrowseArchives = browsesArchives,
            OpenArchive = environment.OpenArchive,
            Log = log.IsWritten ? log : null,
            Tally = progress?.Tally,
            Findings = findings,
        };

        return new DirectoryScanner(environment.ScanFiles, filter, scanOptions);
    }

    private int PrintListing(DiskItem root, GduOptions options)
    {
        DiskListing listing = DiskListingSelector.Select(root, ListingOf(options), invocation.Cancellation);
        TextListingOptions text = TextOptions(options);
        return PrintLines(GduTerminalColours.Choose(options, environment, invocation) is BoldColourText colours
            ? ColouredTextListingFormatter.FormatLines(listing, text, colours)
            : TextListingFormatter.FormatLines(listing, text));
    }

    // What a listing or an export shows of the tree.
    private ListingOptions ListingOf(GduOptions options) =>
        new()
        {
            ShowApparentSize = options.ShowApparentSize,
            Top = (int)Math.Clamp(options.Top, int.MinValue, int.MaxValue),
            Depth = (int)Math.Clamp(options.Depth, int.MinValue, int.MaxValue),
            Summarize = options.Summarize,
            ReverseSort = options.ReverseSort,
            SortBy = options.SortBy,
            SortOrder = options.SortOrder,
            DirectorySeparator = environment.ScanFiles.DirectorySeparator,
        };

    private TextListingOptions TextOptions(GduOptions options)
    {
        TextListingOptions commandLineText = new()
        {
            ShowApparentSize = options.ShowApparentSize,
            ShowItemCount = options.ShowItemCount,
            ShowSymlinkTarget = options.ShowSymlinkTarget,
            NoPrefix = options.NoPrefix,
            UseSIPrefix = options.Si,
            FixedUnit = options.ShowInKib ? FixedSizeUnit.Kilo : FixedSizeUnit.None,
            ShowControlsAsText = environment.OutputIsTerminal(invocation),
        };
        return BlockSizeSetting.ApplyFromEnvironment(commandLineText, environment.ReadVariable);
    }

    // As in gdu, --no-prefix and -k do not change the sizes of an export's progress line.
    private TextListingOptions ProgressTextOptions(GduOptions options) =>
        TextOptions(options.OutputFile.Length > 0 ? options with { NoPrefix = false, ShowInKib = false } : options);

    // Lines go out as they are made, some at a time: a listing can be far larger than its tree, and a write for each would be slow (ADR-0363).
    private int PrintLines(IEnumerable<string> lines)
    {
        StringBuilder held = new();
        foreach (string line in lines)
        {
            invocation.Cancellation.ThrowIfCancellationRequested();
            held.Append(line);
            if (held.Length >= LengthWrittenAtOnce)
            {
                PathBytesOutput.Write(invocation.Output, held.ToString());
                held.Clear();
            }
        }

        return Print(held.ToString());
    }

    private int Print(string text)
    {
        PathBytesOutput.Write(invocation.Output, text);
        return GduExit.Success;
    }
}

using System.Text;
using Snip.Command.Abstractions;
using Snip.Gdu.Options;
using Snip.Gdu.Report.Devices;
using Snip.Gdu.Report.Json;
using Snip.Gdu.Report.Text;
using Snip.Gdu.Scanner;
using Snip.Gdu.Storage;
using Snip.Gdu.Tui;
using Snip.Gdu.Tui.Devices;
using Snip.Gdu.Tui.Loading;

namespace Snip.Gdu;

/// <summary>
/// <c>snip disk</c> in the terminal UI: what the UI shows - a scan, one stored in <c>--db</c>, an imported JSON export or the mounted disks - and what is printed
/// once it has given the terminal back.
/// </summary>
/// <param name="environment">The machine.</param>
/// <param name="invocation">The run's streams.</param>
/// <param name="options">The parsed options.</param>
/// <param name="newScan">Makes a scan of the absolute paths it is given, with the run's options and filters.</param>
/// <param name="newScansOfDisk">Makes what makes the scans of a disk chosen from those listed.</param>
/// <param name="database">Where <c>--db</c> keeps the scans, or <see langword="null"/>.</param>
internal sealed class GduTuiRun(
    GduEnvironment environment,
    SnipInvocation invocation,
    GduOptions options,
    Func<IReadOnlyList<string>, ScanTreeLoad> newScan,
    Func<MountedDisk, IReadOnlyList<MountedDisk>, Func<IReadOnlyList<string>, ScanTreeLoad>> newScansOfDisk,
    ScanDatabase? database)
{
    private const string OpenFailurePrefix = "opening input file: ";
    private const string ReadFailurePrefix = "reading analysis: ";

    /// <summary>Scans and lists the roots.</summary>
    /// <param name="paths">The paths as given.</param>
    /// <param name="roots">The same, absolute.</param>
    /// <returns>gdu's exit code.</returns>
    public int Scan(IReadOnlyList<string> paths, IReadOnlyList<string> roots)
    {
        // gdu checks the roots before it takes the terminal.
        if (ScanRoots.Resolve(paths, environment.ScanFiles).Error is string error)
        {
            return GduExit.Failure(environment, invocation, error);
        }

        return Show(ui => ui.Scan(newScan(roots), invocation.Cancellation));
    }

    /// <summary>Lists an imported export; one that could not be read is an error shown in the UI, one that could not be opened is not.</summary>
    /// <param name="imported">What reading the export gave.</param>
    /// <returns>gdu's exit code.</returns>
    public int Browse(JsonImportOutcome imported)
    {
        string? error = imported.ErrorMessage;
        if (error is not null && error.StartsWith(OpenFailurePrefix, StringComparison.Ordinal))
        {
            return GduExit.Failure(environment, invocation, error);
        }

        string? shown = error is null ? null : "Error reading file: " + error.Replace(ReadFailurePrefix, string.Empty, StringComparison.Ordinal);
        return Show(ui => ui.Browse(new TreeLoadResult(imported.Root, shown), invocation.Cancellation));
    }

    /// <summary>Lists the scan the database holds (<c>--read-from-storage</c>). As in gdu, one that cannot be read is an error before the UI starts.</summary>
    /// <param name="stored">What reading the database gave.</param>
    /// <returns>gdu's exit code.</returns>
    public int BrowseStored(ScanOutcome stored) => stored.Root is null
        ? GduExit.Failure(environment, invocation, stored.Error!)
        : Show(ui => ui.Browse(new TreeLoadResult(stored.Root, null) { IsOfEarlierRun = true }, invocation.Cancellation));

    /// <summary>
    /// Lists the mounted disks, to scan the one the user chooses (<c>--show-disks</c>). They are read before the UI takes the terminal, so
    /// while one does not answer Ctrl+C still ends the run. As in gdu, a failure to read them is an error before the UI starts.
    /// </summary>
    /// <returns>gdu's exit code.</returns>
    public int ShowDisks()
    {
        MountedDiskList mounted = environment.MountedDisks.Read(invocation.Cancellation);
        return mounted.Error is null
            ? Show(ui => ui.ShowDisks(mounted.Disks, invocation.Cancellation))
            : GduExit.Failure(environment, invocation, "loading mount points: " + mounted.Error);
    }

    /// <summary>What the UI is told of the command line, the environment and the scan.</summary>
    internal GduTuiOptions TuiOptions()
    {
        GduTimeFilter timeFilter = GduTimeFilter.Parse(options, environment.Clock.GetUtcNow(), out _)!;
        TextListingOptions sizes = BlockSizeSetting.ApplyFromEnvironment(new TextListingOptions { UseSIPrefix = options.Si }, environment.ReadVariable);
        return new GduTuiOptions
        {
            ShowApparentSize = options.ShowApparentSize,
            ShowRelativeSize = options.ShowRelativeSize,
            ShowItemCount = options.ShowItemCount,
            ShowModificationTime = options.ShowMTime,
            ShowSymlinkTarget = options.ShowSymlinkTarget,
            UseColours = !options.NoColor,
            UseUnicodeBars = !options.NoUnicode && !options.StyleFlag("use-old-size-bar"),
            Colours = Colours(),
            HeaderIsHidden = options.StyleFlag("header.hidden"),
            ShowBarPercentage = options.StyleFlag("show-bar-percentage"),
            ShowItemCountBar = options.StyleFlag("show-item-count-bar"),
            SortBy = options.SortBy,
            SortOrder = options.SortOrder,
            ConfirmQuit = !options.NoConfirmQuit,
            InterruptQuits = options.CtrlCQuits,
            DeletionIsDisabled = options.NoDelete,
            DeletionIsDisabledByTimeFilter = !timeFilter.IsEmpty && environment.ReadVariable("GDU_ALLOW_DELETE_WITH_FILTER") != "1",
            DeletesInBackground = options.DeleteInBackground,
            DeletesInParallel = options.DeleteInParallel,
            TrashCommand = options.TrashCommand,
            ViewingIsDisabled = options.NoViewFile,
            LaunchingIsDisabled = options.NoSpawnShell,
            Shell = options.Shell,
            ChangesWorkingDirectory = options.ChangeCwd,
            UseMouse = options.Mouse,
            CollapsePaths = options.CollapsePath,
            BrowsesAboveRoot = options.BrowseParentDirs,
            TimeFilterText = GduTimeFilterText.Format(timeFilter, environment.TimeZone),
            NewScan = newScan,
            Disks = options.ShowDisks ? Disks() : null,
            Database = database is null ? null : new TuiDatabase(database.StoreChanges, environment.ScanFiles),
            SizeText = sizes,
            DirectorySeparator = environment.ScanFiles.DirectorySeparator,
            TimeZone = environment.TimeZone,
        };
    }

    // A scanned name may hold any character: a control character is not sent to the terminal, nor a byte that is not UTF-8, which is half of a
    // surrogate pair here and which reading the text as runes gives as U+FFFD (gdu's sanitizePathForDisplay).
    private static string WithoutControls(string line) =>
        string.Concat(line.EnumerateRunes().Select(character => (Rune.IsControl(character) ? Rune.ReplacementChar : character).ToString()));

    private TuiDisks Disks() => new(environment.MountedDisks.Read, newScansOfDisk)
    {
        ShowsProgressBar = options.StyleFlag("progress-modal.show-disk-progress-bar"),
        WriteError = invocation.Error.Write,
    };

    private GduTuiColours Colours() => new()
    {
        HeaderText = options.StyleColour("header.text-color"),
        HeaderBackground = options.StyleColour("header.background-color"),
        FooterText = options.StyleColour("footer.text-color"),
        FooterBackground = options.StyleColour("footer.background-color"),
        FooterNumber = options.StyleColour("footer.number-color"),
        SelectedRowText = options.StyleColour("selected-row.text-color"),
        SelectedRowBackground = options.StyleColour("selected-row.background-color"),
        MarkedRowText = options.StyleColour("marked.text-color"),
        MarkedRowBackground = options.StyleColour("marked.background-color"),
        RowNumber = options.StyleColour("result-row.number-color"),
        DirectoryName = options.StyleColour("result-row.directory-color"),
    };

    // A scan the user quit may still run: it is not stored any more.
    private int Show(Func<GduTui, GduTuiOutcome> run)
    {
        GduTuiOutcome outcome = run(new GduTui(TuiOptions(), environment.Terminal));
        database?.Close();
        return End(outcome);
    }

    private int End(GduTuiOutcome outcome)
    {
        if (outcome.Error is not null)
        {
            return GduExit.Failure(environment, invocation, "error creating screen: " + outcome.Error);
        }

        // gdu's own words when the terminal is closed under it: the end of file its screen reads.
        if (outcome.HasLostTerminal)
        {
            WriteUnlessClosed(() => GduExit.Failure(environment, invocation, "EOF"));
            return GduExit.Error;
        }

        if (outcome.ClearsProgressIndicator)
        {
            WriteUnlessClosed(() => invocation.Error.Write(TerminalProgressIndicator.Clear));
        }

        foreach (string line in outcome.PrintedLines)
        {
            WriteUnlessClosed(() => invocation.Output.Write(WithoutControls(line) + "\n"));
        }

        return GduExit.Success;
    }

    // Standard output and error may be the terminal that was closed. gdu ignores that a write to it fails.
    private static void WriteUnlessClosed(Action write)
    {
        try
        {
            write();
        }
        catch (IOException)
        {
            // Nobody is left to read it.
        }
    }
}

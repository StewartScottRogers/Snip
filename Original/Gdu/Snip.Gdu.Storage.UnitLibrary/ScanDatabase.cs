using System.Diagnostics.CodeAnalysis;
using Snip.Gdu.Scanner;
using Snip.Gdu.Scanner.Filters;
using Snip.Gdu.Storage.Badger;
using Snip.Gdu.Storage.Sqlite;
using Snip.SideEffects;

namespace Snip.Gdu.Storage;

/// <summary>
/// gdu's <c>--db</c>: a scan is stored in it, replacing what it held, and <c>--read-from-storage</c> loads it back. A path
/// ending in <c>.badger</c> is a BadgerDB directory, any other an SQLite file. Every error is gdu's text after <c>Error: </c>.
/// </summary>
/// <param name="path">The database's path as given.</param>
/// <param name="windows">Whether error texts are worded as on Windows.</param>
/// <param name="separator">The separator between names in a scanned path.</param>
/// <param name="files">Reads what is at the database's path before it is replaced.</param>
public sealed class ScanDatabase(string path, bool windows, char separator, IScanFileSystem files)
{
    private const string LoadFailure = "reading stored analysis: ";
    private const string OtherVersion = LoadFailure + "the database was written by another version of gdu, scan again to replace it";
    private const string CannotOpen = "creating sqlite analyzer: unable to open database file (14)";

    private readonly DatabaseFileWriter _writer = new(path, windows, files);

    // Set for a BadgerDB directory, which then does everything the SQLite file does below.
    private readonly BadgerScanStore? _badger = IsBadger(path) ? new BadgerScanStore(path, windows, separator, files) : null;

    // The tree this run read from the database or stored in it last.
    private (AnalysisRecord Analysis, DiskDirectory Root)? _held;

    /// <summary>Initializes a new instance of the <see cref="ScanDatabase"/> class.</summary>
    /// <param name="path">The database's path as given.</param>
    /// <param name="windows">Whether error texts are worded as on Windows.</param>
    /// <param name="separator">The separator between names in a scanned path.</param>
    public ScanDatabase(string path, bool windows, char separator)
        : this(path, windows, separator, new SystemScanFileSystem())
    {
    }

    /// <summary>Whether <c>--db</c> names a BadgerDB database.</summary>
    /// <param name="path">The path as given.</param>
    public static bool IsBadger(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        return path.EndsWith(".badger", StringComparison.Ordinal);
    }

    /// <summary>gdu's error when <c>--read-from-storage</c> has no database to read.</summary>
    /// <param name="path">The database's path as given.</param>
    /// <param name="windows">Whether the text is worded as on Windows.</param>
    /// <returns>The error, or <see langword="null"/> when something is at the path, or where a link there leads.</returns>
    public static string? MissingError(string path, bool windows) => MissingError(path, windows, new SystemScanFileSystem());

    /// <summary>As the public overload, looking through <paramref name="disk"/>.</summary>
    internal static string? MissingError(string path, bool windows, IScanFileSystem disk)
    {
        if (UnusablePath.ReasonFor(path, windows) is string reason)
        {
            return "reading the database: " + GoErrorText.StatFailure(path, reason, windows);
        }

        string fullPath = Path.GetFullPath(path);
        if (RegularFileCheck.IsNulDevice(path, disk.IsWindows) || ScanRoots.EntryThroughLink(fullPath, disk) is not null)
        {
            return null;
        }

        return "reading the database: " + (disk.GetEntry(fullPath) is null
            ? GoErrorText.MissingRoot(path, disk.GetEntry(ParentOf(path)), windows)
            : GoErrorText.BrokenLinkRoot(path, BrokenLink.ReasonNotFollowed(fullPath, disk), windows));
    }

    /// <summary>
    /// Checks that nothing but a database of gdu's is at the path, then replaces it with an empty one when the run
    /// scans into it. An SQLite database is also created when nothing is there or when an empty file is.
    /// </summary>
    /// <param name="replace">Whether this run scans into the database.</param>
    /// <returns>The error that stops the run, or <see langword="null"/>.</returns>
    public string? Prepare(bool replace)
    {
        if (UnusablePath.ReasonFor(path, windows) is not null)
        {
            return CannotOpen;
        }

        return _badger is null ? PrepareFile(replace) : _badger.Prepare(replace);
    }

    private string? PrepareFile(bool replace)
    {
        if (_writer.Check.FindRefusal() is string refusal)
        {
            return $"refusing to use {path} as the database: {refusal}";
        }

        return (replace ? Remove() : null) ?? (_writer.Check.GetEntry() is { ApparentSize: > 0 } ? null : CreateEmpty());
    }

    /// <summary>
    /// Keeps the database's file open, as gdu does for a whole run. Windows then lets nothing be renamed over it, so an export to the
    /// same path fails there and the database stays.
    /// </summary>
    /// <returns>What closes it, or <see langword="null"/> when it cannot be opened.</returns>
    public IDisposable? HoldOpen()
    {
        try
        {
            return new FileStream(Path.GetFullPath(path), FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        }
        catch (Exception failure) when (IsFileFailure(failure))
        {
            return null;
        }
    }

    /// <summary>
    /// Runs a scan and stores it. The database is marked unfinished first, so a run that is stopped never leaves a tree
    /// that looks whole. As in gdu, a scan that cannot be stored is shown all the same.
    /// </summary>
    /// <param name="root">What is at the scanned path. Only a directory is stored, as gdu measures a file without scanning.</param>
    /// <param name="scan">Runs the scan.</param>
    /// <returns>The scan as the database gives it back, with its warnings, or its error.</returns>
    public ScanOutcome StoreScan(ScanEntry? root, Func<ScanOutcome> scan)
    {
        ArgumentNullException.ThrowIfNull(scan);
        return root is { Kind: ScanEntryKind.Directory } ? StoreScan(root.FullPath, scan, () => false) : scan();
    }

    /// <summary>As the other overload for a scan its user can stop, of whatever is at the path: what cannot be listed is an empty directory.</summary>
    /// <param name="rootPath">The absolute path that is scanned.</param>
    /// <param name="scan">Runs the scan.</param>
    /// <param name="isStopped">Tells, once the scan is over, whether it was stopped. What it found is then stored as such.</param>
    /// <returns>The scan as the database gives it back, with its warnings, or its error.</returns>
    public ScanOutcome StoreScan(string rootPath, Func<ScanOutcome> scan, Func<bool> isStopped)
    {
        ArgumentNullException.ThrowIfNull(scan);
        ArgumentNullException.ThrowIfNull(isStopped);
        return _badger is null ? StoreScanInFile(rootPath, scan, isStopped) : _badger.StoreScan(rootPath, scan, isStopped);
    }

    private ScanOutcome StoreScanInFile(string rootPath, Func<ScanOutcome> scan, Func<bool> isStopped)
    {
        _writer.Write(new AnalysisRecord(rootPath, AnalysisRecord.Unfinished), []);
        ScanOutcome outcome = scan();
        if (outcome.Root is not DiskDirectory directory)
        {
            return outcome;
        }

        AnalysisRecord analysis = new(rootPath, isStopped() ? AnalysisRecord.Stopped : AnalysisRecord.Complete);
        IReadOnlyList<StoredItem> items = StoredItemList.Of(directory, separator);
        _writer.Write(analysis, items);
        return Hold(analysis, items, outcome.Warnings)!;
    }

    /// <summary>
    /// Stores a tree again whose items were deleted or emptied since <see cref="Load"/> or <see cref="StoreScan(string, Func{ScanOutcome}, Func{bool})"/>
    /// gave it. A stopped scan stays one.
    /// </summary>
    /// <param name="root">The tree. Another than the one the database holds, as an imported export, is not stored.</param>
    /// <returns>Why the database was left as it was, or <see langword="null"/>.</returns>
    public string? StoreChanges(DiskItem root) => _badger is null ? StoreChangesInFile(root) : _badger.StoreChanges(root);

    private string? StoreChangesInFile(DiskItem root) => _held is { } held && held.Root == root
        ? _writer.WriteUnlessChanged(held.Analysis, StoredItemList.Of(held.Root, separator, isStored: true))
        : null;

    /// <summary>Waits until a write that has begun is over, and keeps a scan that still runs from being stored: it stays unfinished.</summary>
    public void Close()
    {
        _writer.Close();
        _badger?.Close();
    }

    /// <summary>Loads the analysis of a path.</summary>
    /// <param name="rootPath">The absolute path that was scanned; it need not exist any more.</param>
    /// <returns>The tree, or the error telling why the database gives none.</returns>
    public ScanOutcome Load(string rootPath) => _badger is null ? LoadFromFile(rootPath) : _badger.Load(rootPath);

    private ScanOutcome LoadFromFile(string rootPath)
    {
        try
        {
            _writer.RememberFile();
            using FileStream file = OpenForReading();
            return LoadChecked(new SqliteDatabaseReader(file), rootPath);
        }
        catch (SqliteCorruptException failure)
        {
            return Failure(LoadFailure + "reading the database: " + failure.Message);
        }
        catch (Exception failure) when (IsFileFailure(failure))
        {
            return Failure(LoadFailure + "reading the database: " + IgnoreFileLines.OpenFailure(path, failure, windows));
        }
    }

    /// <summary>Creates an empty database, and the directories that lead to it.</summary>
    internal string? CreateEmpty()
    {
        string parent = ParentOf(path);
        SideEffectGate.ThrowIfFileWriteRefused(path);
        try
        {
            Directory.CreateDirectory(parent);
        }
        catch (Exception failure) when (IsFileFailure(failure))
        {
            return "creating sqlite analyzer: failed to create parent directory for SQLite database: " + DirectoryFailure(failure);
        }

        return _writer.Write(null, []) is null ? null : CannotOpen;
    }

    /// <summary>Removes the previous database.</summary>
    internal string? Remove()
    {
        SideEffectGate.ThrowIfFileWriteRefused(path);
        try
        {
            if (_writer.Check.GetEntry() is not null)
            {
                AllowRemoval(_writer.Check.FullPath);
                File.Delete(_writer.Check.FullPath);
            }

            return null;
        }
        catch (Exception failure) when (IsFileFailure(failure))
        {
            return "removing the previous database: remove" + IgnoreFileLines.OpenFailure(path, failure, windows)["open".Length..];
        }
    }

    // Go removes a read-only file too. Elsewhere the directory alone decides, and changing the mode would go through a link.
    [ExcludeFromCodeCoverage(Justification = "Only Windows has read-only files that cannot be removed, so no one system runs both ways.")]
    private static void AllowRemoval(string fullPath)
    {
        if (OperatingSystem.IsWindows())
        {
            File.SetAttributes(fullPath, FileAttributes.Normal);
        }
    }

    private static ScanOutcome Failure(string error) => new(null, error, []);

    /// <summary>Whether an exception is the operating system refusing a file, which is answered in gdu's words.</summary>
    internal static bool IsFileFailure(Exception failure) => failure is IOException or UnauthorizedAccessException;

    /// <summary>The directory that holds a path; a file system's root holds itself.</summary>
    internal static string ParentOf(string path) => Path.GetDirectoryName(Path.GetFullPath(path)) ?? path;

    private ScanOutcome LoadChecked(SqliteDatabaseReader database, string rootPath)
    {
        if (CheckAnalysis(database, rootPath, out AnalysisRecord? analysis) is string error)
        {
            return Failure(error);
        }

        try
        {
            return Hold(analysis!, GduSqliteDatabase.ReadItems(database), []) ?? Failure(LoadFailure + "sql: no rows in result set");
        }
        catch (SqliteCorruptException failure)
        {
            return Failure(LoadFailure + failure.Message);
        }
    }

    // Null when no row is without a parent.
    private ScanOutcome? Hold(AnalysisRecord analysis, IEnumerable<StoredItem> items, IReadOnlyList<string> warnings)
    {
        if (new StoredTree(items, separator).Build(analysis.Root) is not DiskDirectory root)
        {
            return null;
        }

        _held = (analysis, root);
        return new ScanOutcome(root, null, warnings);
    }

    // gdu's checkAnalysis.
    private static string? CheckAnalysis(SqliteDatabaseReader database, string rootPath, out AnalysisRecord? analysis)
    {
        analysis = null;
        IReadOnlyDictionary<string, string> metadata = GduSqliteDatabase.ReadMetadata(database);
        if (metadata.TryGetValue(GduSqliteDatabase.AnalysisKey, out string? json))
        {
            analysis = AnalysisRecord.Parse(json);
            return analysis is null ? OtherVersion : CheckRecord(analysis, rootPath);
        }

        // A gdu from before the record left the path alone, and its rows.
        bool isOlder = metadata.GetValueOrDefault(GduSqliteDatabase.RootPathKey) == rootPath && GduSqliteDatabase.ReadItems(database).Any();
        return isOlder ? OtherVersion : $"{LoadFailure}the database holds no analysis of {rootPath}";
    }

    /// <summary>gdu's <c>checkAnalysis</c> for a record both databases keep: whether it is of this path, and finished.</summary>
    internal static string? CheckRecord(AnalysisRecord analysis, string rootPath)
    {
        if (analysis.Root != rootPath)
        {
            return $"{LoadFailure}the database holds no analysis of {rootPath}, it holds the analysis of {analysis.Root}";
        }

        return analysis.State switch
        {
            AnalysisRecord.Complete or AnalysisRecord.Stopped => null,
            AnalysisRecord.Unfinished => $"{LoadFailure}{rootPath}: the stored analysis is incomplete, scan again",
            _ => OtherVersion,
        };
    }

    private FileStream OpenForReading() => new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

    /// <summary>Go's error for a directory it cannot make: it names the ancestor that is a file, otherwise the directory.</summary>
    internal string DirectoryFailure(Exception failure)
    {
        string? directory = Path.GetDirectoryName(path);
        while (!string.IsNullOrEmpty(directory) && !File.Exists(directory))
        {
            directory = Path.GetDirectoryName(directory);
        }

        return string.IsNullOrEmpty(directory)
            ? "mkdir" + IgnoreFileLines.OpenFailure(Path.GetDirectoryName(path)!, failure, windows)["open".Length..]
            : $"mkdir {directory}: {(windows ? "The system cannot find the path specified." : "not a directory")}";
    }
}

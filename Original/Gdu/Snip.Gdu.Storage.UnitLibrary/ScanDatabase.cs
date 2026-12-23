using Snip.Gdu.Report.Json;
using Snip.Gdu.Scanner;
using Snip.Gdu.Scanner.Filters;
using Snip.Gdu.Storage.Sqlite;
using Snip.SideEffects;

namespace Snip.Gdu.Storage;

/// <summary>
/// gdu's <c>--db</c> as an SQLite file on disk: a scan is stored in it, replacing what it held, and
/// <c>--read-from-storage</c> loads it back. Every error is gdu's text after <c>Error: </c>.
/// </summary>
/// <param name="path">The database's path as given.</param>
/// <param name="windows">Whether error texts are worded as on Windows.</param>
/// <param name="separator">The separator between names in a scanned path.</param>
public sealed class ScanDatabase(string path, bool windows, char separator)
{
    private const string LoadFailure = "reading stored analysis: ";
    private const string OtherVersion = LoadFailure + "the database was written by another version of gdu, scan again to replace it";

    /// <summary>Whether <c>--db</c> names a BadgerDB database, which this class does not read or write.</summary>
    /// <param name="path">The path as given.</param>
    public static bool IsBadger(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        return path.EndsWith(".badger", StringComparison.Ordinal);
    }

    /// <summary>gdu's error when <c>--read-from-storage</c> has no database to read.</summary>
    /// <param name="path">The database's path as given.</param>
    /// <param name="windows">Whether the text is worded as on Windows.</param>
    /// <returns>The error, or <see langword="null"/> when something is at the path.</returns>
    public static string? MissingError(string path, bool windows)
    {
        if (Path.Exists(path))
        {
            return null;
        }

        ScanEntry? parent = new SystemScanFileSystem(windows).GetEntry(ParentOf(path));
        return "reading the database: " + GoErrorText.MissingRoot(path, parent, windows);
    }

    /// <summary>
    /// Checks that nothing but a database of gdu's is at the path, then creates an empty one there when the run
    /// replaces it, when nothing is there or when an empty file is.
    /// </summary>
    /// <param name="replace">Whether this run scans into the database.</param>
    /// <returns>The error that stops the run, or <see langword="null"/>.</returns>
    public string? Prepare(bool replace)
    {
        if (CheckIsGdus() is string refusal)
        {
            return $"refusing to use {path} as the database: {refusal}";
        }

        return (replace ? Remove() : null) ?? (GetEntry() is { ApparentSize: > 0 } ? null : CreateEmpty());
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
        if (root is not { Kind: ScanEntryKind.Directory })
        {
            return scan();
        }

        TrySave(new AnalysisRecord(root.FullPath, AnalysisRecord.Unfinished), []);
        ScanOutcome outcome = scan();
        if (outcome.Root is not DiskDirectory directory)
        {
            return outcome;
        }

        IReadOnlyList<StoredItem> items = StoredItemList.Of(directory, separator);
        TrySave(new AnalysisRecord(root.FullPath, AnalysisRecord.Complete), items);
        return new ScanOutcome(new StoredTree(items, separator).Build(root.FullPath), null, outcome.Warnings);
    }

    /// <summary>Loads the analysis of a path.</summary>
    /// <param name="rootPath">The absolute path that was scanned; it need not exist any more.</param>
    /// <returns>The tree, or the error telling why the database gives none.</returns>
    public ScanOutcome Load(string rootPath)
    {
        try
        {
            using FileStream file = OpenForReading();
            SqliteDatabaseReader database = new(file);
            return CheckAnalysis(database, rootPath) is string error ? Failure(error) : LoadItems(database, rootPath);
        }
        catch (SqliteCorruptException failure)
        {
            return Failure(LoadFailure + "reading the database: " + failure.Message);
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

        return TrySave(null, []) ? null : "creating sqlite analyzer: unable to open database file (14)";
    }

    /// <summary>Removes the previous database.</summary>
    internal string? Remove()
    {
        SideEffectGate.ThrowIfFileWriteRefused(path);
        try
        {
            if (Path.Exists(path))
            {
                // Go removes a read-only file too.
                File.SetAttributes(path, FileAttributes.Normal);
                File.Delete(path);
            }

            return null;
        }
        catch (Exception failure) when (IsFileFailure(failure))
        {
            return "removing the previous database: remove" + IgnoreFileLines.OpenFailure(path, failure, windows)["open".Length..];
        }
    }

    private static ScanOutcome Failure(string error) => new(null, error, []);

    /// <summary>Whether an exception is the operating system refusing a file, which is answered in gdu's words.</summary>
    internal static bool IsFileFailure(Exception failure) => failure is IOException or UnauthorizedAccessException;

    /// <summary>The directory that holds a path; a file system's root holds itself.</summary>
    internal static string ParentOf(string path) => Path.GetDirectoryName(Path.GetFullPath(path)) ?? path;

    private ScanOutcome LoadItems(SqliteDatabaseReader database, string rootPath)
    {
        try
        {
            DiskDirectory? root = new StoredTree(GduSqliteDatabase.ReadItems(database), separator).Build(rootPath);
            return root is null ? Failure(LoadFailure + "sql: no rows in result set") : new ScanOutcome(root, null, []);
        }
        catch (SqliteCorruptException failure)
        {
            return Failure(LoadFailure + failure.Message);
        }
    }

    // gdu's checkAnalysis.
    private static string? CheckAnalysis(SqliteDatabaseReader database, string rootPath)
    {
        IReadOnlyDictionary<string, string> metadata = GduSqliteDatabase.ReadMetadata(database);
        if (metadata.TryGetValue(GduSqliteDatabase.AnalysisKey, out string? json))
        {
            return AnalysisRecord.Parse(json) is AnalysisRecord analysis ? CheckRecord(analysis, rootPath) : OtherVersion;
        }

        // A gdu from before the record left the path alone, and its rows.
        bool isOlder = metadata.GetValueOrDefault(GduSqliteDatabase.RootPathKey) == rootPath && GduSqliteDatabase.ReadItems(database).Any();
        return isOlder ? OtherVersion : $"{LoadFailure}the database holds no analysis of {rootPath}";
    }

    private static string? CheckRecord(AnalysisRecord analysis, string rootPath)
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

    // What is at the path itself: a link is not followed.
    private ScanEntry? GetEntry() => new SystemScanFileSystem(windows).GetEntry(path);

    // gdu's checkSqliteDatabase: anything it did not create must stay untouched.
    private string? CheckIsGdus()
    {
        ScanEntry? entry = GetEntry();
        if (entry is { Kind: not ScanEntryKind.RegularFile })
        {
            return "it is not a regular file";
        }

        try
        {
            return entry is { ApparentSize: > 0 } ? CheckContents() : null;
        }
        catch (SqliteCorruptException failure)
        {
            return failure.Message;
        }
        catch (Exception failure) when (IsFileFailure(failure))
        {
            return IgnoreFileLines.OpenFailure(path, failure, windows);
        }
    }

    private string? CheckContents()
    {
        using FileStream file = OpenForReading();
        byte[] start = new byte[SqliteFormat.Magic.Length];
        file.ReadAtLeast(start, start.Length, throwOnEndOfStream: false);
        if (!SqliteFormat.Magic.SequenceEqual(start))
        {
            return "it is not an SQLite database";
        }

        string? foreign = GduSqliteDatabase.FindForeignTable(new SqliteDatabaseReader(file));
        return foreign is null ? null : $"it holds the table {GoQuotedText.Quote(foreign)}, which gdu does not create";
    }

    private FileStream OpenForReading() => new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

    // Written beside the database and renamed over it, so a run that is killed leaves the database as it was.
    private bool TrySave(AnalysisRecord? analysis, IReadOnlyList<StoredItem> items)
    {
        SideEffectGate.ThrowIfFileWriteRefused(path);
        string written = $"{path}.{Guid.NewGuid():N}.tmp";
        try
        {
            using (FileStream file = new(written, FileMode.CreateNew, FileAccess.Write))
            {
                GduSqliteDatabase.Write(file, analysis, items);
            }

            File.Move(written, path, overwrite: true);
            return true;
        }
        catch (Exception failure) when (IsFileFailure(failure))
        {
            File.Delete(written);
            return false;
        }
    }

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

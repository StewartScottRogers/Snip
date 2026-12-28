using Snip.Gdu.Scanner;
using Snip.Gdu.Scanner.Filters;
using Snip.SideEffects;
using Snip.UnixPaths;

namespace Snip.Gdu.Storage.Badger;

/// <summary>
/// gdu's <c>--db</c> as a badger database: a directory that holds one record for each scanned directory, and one that says
/// which scan they are. What <see cref="ScanDatabase"/> does for an SQLite file, this does for a path ending in <c>.badger</c>.
/// </summary>
/// <param name="path">The database's path as given.</param>
/// <param name="windows">Whether error texts are worded, and locks looked for, as on Windows.</param>
/// <param name="separator">The separator between names in a scanned path.</param>
/// <param name="files">Reads what is at the database's path.</param>
internal sealed class BadgerScanStore(string path, bool windows, char separator, IScanFileSystem files)
{
    private const string LoadFailure = "reading stored analysis: ";
    private const string OtherVersion = LoadFailure + "the database was written by another version of gdu, scan again to replace it";

    // No path starts with a NUL, so no directory's record has this key.
    private static readonly byte[] AnalysisKey = [0, .. "analysis"u8];

    private readonly BadgerDirectory _directory = new(path, windows, files);
    private readonly GduRecordTree _tree = new(separator);
    private readonly Lock _writing = new();
    private bool _isClosed;

    // The tree this run read or stored last, and how the files looked then.
    private (AnalysisRecord Analysis, DiskDirectory Root, string Files)? _held;

    /// <summary>Checks that the path may be used, and replaces the database there with an empty one when the run scans.</summary>
    /// <returns>The error that stops the run, or <see langword="null"/>.</returns>
    /// <exception cref="SideEffectRefusedException">File writes are refused here.</exception>
    public string? Prepare(bool replace)
    {
        if (_directory.FindRefusal() is string refusal)
        {
            return $"refusing to use {path} as the database: {refusal}";
        }

        if (!replace)
        {
            return null;
        }

        if (_directory.Empty() is string failure)
        {
            return "removing the previous database: " + failure;
        }

        // As in gdu, a database that cannot be written does not keep the scan from being shown.
        _directory.Create();
        return null;
    }

    /// <summary>Runs a scan and stores it, marked unfinished until everything is written. A scan that cannot be stored is shown all the same.</summary>
    /// <param name="rootPath">The absolute path that is scanned.</param>
    /// <param name="scan">Runs the scan.</param>
    /// <param name="isStopped">Tells, once the scan is over, whether it was stopped.</param>
    /// <returns>The scan.</returns>
    public ScanOutcome StoreScan(string rootPath, Func<ScanOutcome> scan, Func<bool> isStopped)
    {
        Write(new AnalysisRecord(rootPath, AnalysisRecord.Unfinished), null);
        ScanOutcome outcome = scan();
        if (outcome.Root is DiskDirectory root)
        {
            AnalysisRecord analysis = new(rootPath, isStopped() ? AnalysisRecord.Stopped : AnalysisRecord.Complete);
            Write(analysis, root);
            _held = (analysis, root, DescribeFiles());
        }

        return outcome;
    }

    /// <summary>Stores a tree again whose items were deleted or emptied, when it is the one the database holds and nobody else changed it since.</summary>
    /// <returns>Why the database was left as it was, or <see langword="null"/>.</returns>
    public string? StoreChanges(DiskItem root)
    {
        if (_held is not { } held || held.Root != root)
        {
            return null;
        }

        return SideEffectGate.FindFileWriteRefusal(path) ?? FindChangeObstacle(held.Files) ?? WriteChanges(held.Analysis, held.Root);
    }

    private string? FindChangeObstacle(string filesThen)
    {
        if (_directory.IsInUse())
        {
            return "another process is using this badger database";
        }

        return DescribeFiles() == filesThen ? null : $"another program has changed {path}";
    }

    /// <summary>Waits until a write that has begun is over, and lets none begin any more.</summary>
    public void Close()
    {
        lock (_writing)
        {
            _isClosed = true;
        }
    }

    /// <summary>Loads the analysis of a path.</summary>
    /// <returns>The tree, or the error telling why the database gives none.</returns>
    public ScanOutcome Load(string rootPath)
    {
        try
        {
            if (_directory.IsInUse())
            {
                return OpenFailure("Another process is using this Badger database");
            }

            return LoadFrom(BadgerDatabaseReader.Open(_directory.FullPath, _directory.List()), rootPath);
        }
        catch (Exception failure) when (BadgerCorruptException.IsExpected(failure))
        {
            return OpenFailure(failure.Message);
        }
    }

    private ScanOutcome OpenFailure(string reason) => Failure($"{LoadFailure}reading the database: opening the badger database {path}: {reason}");

    private static ScanOutcome Failure(string error) => new(null, error, []);

    private ScanOutcome LoadFrom(BadgerDatabaseReader database, string rootPath)
    {
        if (database.Get(AnalysisKey) is not ReadOnlyMemory<byte> info)
        {
            // A gdu from before the record left the directories alone.
            return Failure(database.Get(PathBytes.Of(rootPath)) is null ? $"{LoadFailure}the database holds no analysis of {rootPath}" : OtherVersion);
        }

        AnalysisRecord? analysis = AnalysisRecord.Parse(PathBytes.TextOf(info.Span), GduRecord.CurrentFormat);
        if (analysis is null)
        {
            return Failure(OtherVersion);
        }

        return ScanDatabase.CheckRecord(analysis, rootPath) is string error ? Failure(error) : LoadTree(database, analysis, rootPath);
    }

    private ScanOutcome LoadTree(BadgerDatabaseReader database, AnalysisRecord analysis, string rootPath)
    {
        if (FindRecord(database, rootPath) is not GduRecord record)
        {
            return Failure($"{LoadFailure}the database holds no analysis of {rootPath}");
        }

        if (record.Format != GduRecord.CurrentFormat)
        {
            return Failure(OtherVersion);
        }

        DiskDirectory root = _tree.Build(record, rootPath, childPath => FindRecord(database, childPath));
        _held = (analysis, root, DescribeFiles());
        return new ScanOutcome(root, null, []);
    }

    private static GduRecord? FindRecord(BadgerDatabaseReader database, string directoryPath) =>
        database.Get(PathBytes.Of(directoryPath)) is ReadOnlyMemory<byte> value ? GduRecord.Parse(value) : null;

    private string? WriteChanges(AnalysisRecord analysis, DiskDirectory root)
    {
        string? failure = Write(analysis, root);
        _held = (analysis, root, DescribeFiles());
        return failure;
    }

    // Adds the directories' records, when there is a tree, then what says which analysis they are: it counts only once they are there.
    private string? Write(AnalysisRecord analysis, DiskDirectory? root)
    {
        lock (_writing)
        {
            if (_isClosed)
            {
                return "the run has ended";
            }

            SideEffectGate.ThrowIfFileWriteRefused(path);
            try
            {
                IReadOnlyList<ScanEntry> entries = _directory.List();
                ulong version = BadgerDatabaseReader.Open(_directory.FullPath, entries).MaxVersion + 1;
                IEnumerable<(byte[] Key, byte[] Value)> records = root is null ? [] : _tree.Records(root, analysis.Root);
                return BadgerDatabaseWriter.Append(_directory.FullPath, entries, version, records.Append((AnalysisKey, PathBytes.Of(analysis.ToJson(GduRecord.CurrentFormat)))));
            }
            catch (Exception failure) when (BadgerCorruptException.IsExpected(failure))
            {
                return failure.Message;
            }
        }
    }

    private string DescribeFiles()
    {
        try
        {
            return string.Join('/', _directory.List().Select(file => $"{file.Name}:{file.ApparentSize}:{file.ModificationTime.UtcTicks}"));
        }
        catch (DirectoryReadException)
        {
            return string.Empty;
        }
    }
}

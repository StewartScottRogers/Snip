using System.Diagnostics.CodeAnalysis;
using Snip.Gdu.Scanner;
using Snip.Gdu.Scanner.Filters;
using Snip.SideEffects;

namespace Snip.Gdu.Storage;

/// <summary>
/// Writes the database's file, always whole: beside it, then renamed over it, so a run that is killed or a disk that is full leaves
/// the database as it was. It writes one at a time, and nothing once it is closed. What is at the path is looked at again just before
/// the renaming, as a scan can take long: only what a run may replace at its start is replaced then.
/// </summary>
/// <param name="path">The database's path as given.</param>
/// <param name="windows">Whether error texts are worded as on Windows.</param>
/// <param name="files">Reads what is at the path before it is replaced.</param>
internal sealed class DatabaseFileWriter(string path, bool windows, IScanFileSystem files)
{
    // What SQLite leaves beside a database whose last change was not finished: it would be applied to whatever is there next.
    private static readonly string[] UnfinishedChangeSuffixes = ["-journal", "-wal"];

    private readonly Lock _writing = new();
    private (long Length, DateTimeOffset Modified)? _known;
    private bool _isClosed;

    /// <summary>Tells what is at the path and whether it may be replaced.</summary>
    public DatabasePathCheck Check { get; } = new(path, windows, files);

    private string FullPath => Check.FullPath;

    /// <summary>Remembers the file as it is now, for <see cref="WriteUnlessChanged"/>.</summary>
    public void RememberFile() => _known = LookAtFile();

    /// <summary>Writes the database, over a database of gdu's, an empty file or nothing (<see cref="DatabasePathCheck.FindRefusal"/>).</summary>
    /// <param name="analysis">What it holds, or <see langword="null"/> for a database without an analysis.</param>
    /// <param name="items">The rows of the analysis, in id order.</param>
    /// <returns>Why it could not be written, or <see langword="null"/>.</returns>
    /// <exception cref="SideEffectRefusedException">File writes are refused here.</exception>
    public string? Write(AnalysisRecord? analysis, IReadOnlyList<StoredItem> items)
    {
        lock (_writing)
        {
            return _isClosed ? "the run has ended" : WriteBesideAndMove(analysis, items);
        }
    }

    /// <summary>Writes the database if it is still what this run last read or wrote, and may be written to.</summary>
    /// <param name="analysis">What it holds.</param>
    /// <param name="items">The rows of the analysis, in id order.</param>
    /// <returns>Why it was left alone, or <see langword="null"/>.</returns>
    public string? WriteUnlessChanged(AnalysisRecord analysis, IReadOnlyList<StoredItem> items)
    {
        lock (_writing)
        {
            return SideEffectGate.FindFileWriteRefusal(path) ?? FindChangeByOthers() ?? Write(analysis, items);
        }
    }

    /// <summary>Waits for a write that has begun, and lets none begin any more.</summary>
    public void Close()
    {
        lock (_writing)
        {
            _isClosed = true;
        }
    }

    private string? WriteBesideAndMove(AnalysisRecord? analysis, IReadOnlyList<StoredItem> items)
    {
        SideEffectGate.ThrowIfFileWriteRefused(path);
        string written = $"{FullPath}.{Guid.NewGuid():N}.tmp";
        string? failure = WriteAndMove(written, analysis, items);
        if (failure is not null)
        {
            RemoveIfPossible(written);
        }

        return failure;
    }

    private string? WriteAndMove(string written, AnalysisRecord? analysis, IReadOnlyList<StoredItem> items)
    {
        try
        {
            using (FileStream file = new(written, FileMode.CreateNew, FileAccess.Write))
            {
                CopyPermissions(FullPath, written);
                GduSqliteDatabase.Write(file, analysis, items);
            }

            return MoveOverDatabase(written);
        }
        catch (Exception failure) when (ScanDatabase.IsFileFailure(failure))
        {
            return IgnoreFileLines.OpenFailure(path, failure, windows);
        }
    }

    // Keep the look and the renaming next to each other: what is put at the path between them is lost.
    private string? MoveOverDatabase(string written)
    {
        bool isReplacing = Check.GetEntry() is not null;
        if (Check.FindRefusal() is string refusal)
        {
            return refusal;
        }

        File.Move(written, FullPath, overwrite: isReplacing);
        RememberFile();
        return null;
    }

    private static void RemoveIfPossible(string written)
    {
        try
        {
            File.Delete(written);
        }
        catch (Exception failure) when (ScanDatabase.IsFileFailure(failure))
        {
            // Its directory is gone or closed: the write has failed already, for the same reason.
        }
    }

    private string? FindChangeByOthers()
    {
        if (Array.Find(UnfinishedChangeSuffixes, suffix => new FileInfo(FullPath + suffix) is { Exists: true, Length: > 0 }) is string suffix)
        {
            return $"{path}{suffix} holds a change another program has not finished";
        }

        // Looked at before it is opened: opening a pipe would wait for its other end.
        if (LookAtFile() is { } there && !there.Equals(_known))
        {
            return $"another program has changed {path}";
        }

        try
        {
            // Renaming over a file asks nothing of the file itself: one that is read-only or locked is left alone here.
            new FileStream(FullPath, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite | FileShare.Delete).Dispose();
        }
        catch (Exception failure) when (ScanDatabase.IsFileFailure(failure))
        {
            return IgnoreFileLines.OpenFailure(path, failure, windows);
        }

        return null;
    }

    // What is at the path itself: a link is not followed.
    private (long Length, DateTimeOffset Modified)? LookAtFile() =>
        Check.GetEntry() is { } entry ? (entry.ApparentSize, entry.ModificationTime) : null;

    // A database only its owner may read stays so.
    [ExcludeFromCodeCoverage(Justification = "Windows has no such permissions, so no one system runs both ways.")]
    private static void CopyPermissions(string source, string target)
    {
        if (!OperatingSystem.IsWindows() && File.Exists(source))
        {
            File.SetUnixFileMode(target, File.GetUnixFileMode(source));
        }
    }
}

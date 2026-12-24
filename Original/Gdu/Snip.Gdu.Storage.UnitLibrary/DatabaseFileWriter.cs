using System.Diagnostics.CodeAnalysis;
using Snip.Gdu.Scanner.Filters;
using Snip.SideEffects;

namespace Snip.Gdu.Storage;

/// <summary>
/// Writes the database's file, always whole: beside it, then renamed over it, so a run that is killed or a disk that is full leaves
/// the database as it was. It writes one at a time, and nothing once it is closed.
/// </summary>
/// <param name="path">The database's path as given. Where it leads is settled by the first use, as the terminal UI can move the working directory.</param>
/// <param name="windows">Whether error texts are worded as on Windows.</param>
internal sealed class DatabaseFileWriter(string path, bool windows)
{
    // What SQLite leaves beside a database whose last change was not finished: it would be applied to whatever is there next.
    private static readonly string[] UnfinishedChangeSuffixes = ["-journal", "-wal"];

    private readonly Lock _writing = new();
    private string? _fullPath;
    private (long Length, DateTime Modified) _known;
    private bool _isClosed;

    private string FullPath => _fullPath ??= Path.GetFullPath(path);

    /// <summary>Remembers the file as it is now, for <see cref="WriteUnlessChanged"/>.</summary>
    public void RememberFile() => _known = LookAtFile();

    /// <summary>Writes the database, whatever is there.</summary>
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
        try
        {
            using (FileStream file = new(written, FileMode.CreateNew, FileAccess.Write))
            {
                CopyPermissions(FullPath, written);
                GduSqliteDatabase.Write(file, analysis, items);
            }

            File.Move(written, FullPath, overwrite: true);
            RememberFile();
            return null;
        }
        catch (Exception failure) when (ScanDatabase.IsFileFailure(failure))
        {
            File.Delete(written);
            return IgnoreFileLines.OpenFailure(path, failure, windows);
        }
    }

    private string? FindChangeByOthers()
    {
        if (Array.Find(UnfinishedChangeSuffixes, suffix => new FileInfo(FullPath + suffix) is { Exists: true, Length: > 0 }) is string suffix)
        {
            return $"{path}{suffix} holds a change another program has not finished";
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

        return LookAtFile() == _known ? null : $"another program has changed {path}";
    }

    private (long Length, DateTime Modified) LookAtFile()
    {
        FileInfo file = new(FullPath);
        return file.Exists ? (file.Length, file.LastWriteTimeUtc) : default;
    }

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

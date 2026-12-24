using Snip.Gdu.Report.Json;
using Snip.Gdu.Scanner;
using Snip.Gdu.Scanner.Filters;
using Snip.Gdu.Storage.Sqlite;

namespace Snip.Gdu.Storage;

/// <summary>
/// Tells what is at the database's path and whether a run may replace it, as gdu's <c>checkSqliteDatabase</c> does: anything gdu did
/// not create must stay untouched. A link is not followed, and what is no regular file is never opened.
/// </summary>
/// <param name="path">The database's path as given. Where it leads is settled by the first use, as the terminal UI can move the working directory.</param>
/// <param name="windows">Whether error texts are worded as on Windows.</param>
/// <param name="files">Reads what is at the path.</param>
internal sealed class DatabasePathCheck(string path, bool windows, IScanFileSystem files)
{
    private const string NotRegular = "it is not a regular file";

    private string? _fullPath;

    /// <summary>The database's absolute path.</summary>
    public string FullPath => _fullPath ??= Path.GetFullPath(path);

    /// <summary>What is at the path itself, or <see langword="null"/> when nothing is.</summary>
    public ScanEntry? GetEntry() => files.GetEntry(FullPath);

    /// <summary>Why what is at the path now may not be replaced, or <see langword="null"/> when it is a database of gdu's, an empty file or nothing.</summary>
    public string? FindRefusal()
    {
        if (IsNulDevice(path, files.IsWindows))
        {
            return NotRegular;
        }

        ScanEntry? entry = GetEntry();
        if (entry is null)
        {
            return null;
        }

        return IsRegularFile(entry) ? FindContentRefusal(entry) : NotRegular;
    }

    /// <summary>Whether a path names Windows' <c>NUL</c>, which <c>System.IO</c> says is not there.</summary>
    /// <param name="path">The path as given.</param>
    /// <param name="isWindows">Whether the machine runs Windows.</param>
    public static bool IsNulDevice(string path, bool isWindows) =>
        // Path.GetFileName takes all of \\.\NUL for a root, and gives no name.
        isWindows && path.AsSpan(path.AsSpan().LastIndexOfAny('\\', '/') + 1).Equals("NUL", StringComparison.OrdinalIgnoreCase);

    // Without lstat (musl, an unknown processor) System.IO calls a pipe, a socket and a device a regular file of no bytes, so there an
    // empty file is refused with them.
    private bool IsRegularFile(ScanEntry entry) =>
        entry is { Kind: ScanEntryKind.RegularFile, IsPipeSocketOrDevice: false } && (files.IsWindows || entry.Inode is not null || entry.ApparentSize > 0);

    private string? FindContentRefusal(ScanEntry entry)
    {
        try
        {
            return entry.ApparentSize > 0 ? CheckContents() : null;
        }
        catch (SqliteCorruptException failure)
        {
            return failure.Message;
        }
        catch (Exception failure) when (ScanDatabase.IsFileFailure(failure))
        {
            return IgnoreFileLines.OpenFailure(path, failure, windows);
        }
    }

    private string? CheckContents()
    {
        using FileStream file = new(FullPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        byte[] start = new byte[SqliteFormat.Magic.Length];
        file.ReadAtLeast(start, start.Length, throwOnEndOfStream: false);
        if (!SqliteFormat.Magic.SequenceEqual(start))
        {
            return "it is not an SQLite database";
        }

        string? foreign = GduSqliteDatabase.FindForeignTable(new SqliteDatabaseReader(file));
        return foreign is null ? null : $"it holds the table {GoQuotedText.Quote(foreign)}, which gdu does not create";
    }
}

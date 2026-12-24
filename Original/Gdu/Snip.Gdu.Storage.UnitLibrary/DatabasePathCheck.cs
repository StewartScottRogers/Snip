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
        return RegularFileCheck.IsNulDevice(path, files.IsWindows) ? NotRegular : FindRefusalOf(GetEntry());
    }

    /// <summary>As <see cref="FindRefusal"/>, for what a look at the path has just found.</summary>
    /// <param name="entry">What is there, or <see langword="null"/> for nothing.</param>
    public string? FindRefusalOf(ScanEntry? entry)
    {
        if (entry is null)
        {
            return null;
        }

        return RegularFileCheck.IsRegularFile(entry, files.IsWindows) ? FindContentRefusal(entry) : NotRegular;
    }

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

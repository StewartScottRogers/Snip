using Snip.Csvkit.Sql;

namespace Snip.Csvkit.Sqlite.Writing;

/// <summary>
/// Finds what another program's unfinished transaction leaves beside a database file: a hot rollback journal or a
/// write-ahead log (<c>fileformat2.html</c> 1.1, 3 and 4). With one there, the database file alone is not the database, and
/// SQLite would apply the old journal to a new file of the same name.
/// </summary>
internal static class SqliteUnfinishedTransaction
{
    // Section 3: the journal header's fields, before the padding. journal_mode=PERSIST zeroes them to end a transaction.
    private const int JournalHeaderLength = 28;

    /// <summary>
    /// Refuses a database with such a file beside it, or beside the symbolic link it was opened through: SQLite on Windows
    /// names both files after the link, and on Linux and macOS after the file it leads to (ADR-0296).
    /// </summary>
    /// <param name="files">The file system.</param>
    /// <param name="path">The database's path as it was given.</param>
    /// <param name="resolvedPath">The full path it leads to, whether or not there is a file.</param>
    /// <exception cref="SqlException">There is one.</exception>
    /// <exception cref="IOException">There is something of that name that cannot be read as a file.</exception>
    /// <exception cref="UnauthorizedAccessException">There is a file that may not be read, or a folder of that name.</exception>
    internal static void RequireNone(ISqliteFileStore files, string path, string resolvedPath)
    {
        RequireNoneBeside(files, resolvedPath);
        if (path != resolvedPath)
        {
            RequireNoneBeside(files, path);
        }
    }

    private static void RequireNoneBeside(ISqliteFileStore files, string path)
    {
        if (HasContent(files, path + "-journal", JournalHeaderLength))
        {
            throw Refusal("a rollback journal", path + "-journal");
        }

        // Any byte of a log counts: an empty one is all a finished checkpoint leaves.
        if (HasContent(files, path + "-wal", 0))
        {
            throw Refusal("a write-ahead log", path + "-wal");
        }
    }

    /// <summary>Whether the file exists and, in its first bytes, holds any that is not zero; with no such count, any byte at all.</summary>
    private static bool HasContent(ISqliteFileStore files, string path, int headerLength)
    {
        using Stream? file = files.OpenRead(path);
        if (file is null || file.Length == 0)
        {
            return false;
        }

        byte[] header = new byte[headerLength];
        file.ReadAtLeast(header, headerLength, throwOnEndOfStream: false);
        return headerLength == 0 || header.AsSpan().ContainsAnyExcept((byte)0);
    }

    private static SqlException Refusal(string kind, string path) =>
        new($"{kind} beside it, {path}, holds a transaction that is not finished; close the programs using the database, or open it with sqlite3 to recover it");
}

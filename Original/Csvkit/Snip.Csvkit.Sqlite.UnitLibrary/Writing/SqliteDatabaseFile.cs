using Snip.Csvkit.Sql;
using Snip.Csvkit.Sql.Session;
using Snip.Csvkit.Sqlite.Reading;

namespace Snip.Csvkit.Sqlite.Writing;

/// <summary>
/// A SQLite 3 database file and a session over its contents. <see cref="Save"/> writes the session to a new file beside the
/// database and then renames it over the database, so the path always holds the old database or the new one, whole
/// (ADR-0174).
/// </summary>
public sealed class SqliteDatabaseFile
{
    private readonly string givenPath;
    private readonly string path;
    private readonly ISqliteFileStore files;
    private readonly SqliteDatabase database;

    // The file as it was read or last saved; null while there is none.
    private SqliteFileContents? stored;

    private SqliteDatabaseFile(string givenPath, string path, ISqliteFileStore files, SqliteDatabase database, SqliteFileContents? stored)
    {
        this.givenPath = givenPath;
        this.path = path;
        this.files = files;
        this.database = database;
        this.stored = stored;
    }

    /// <summary>The session over the file's tables, rows, indexes and views.</summary>
    public SqlSession Session => database.Session;

    /// <summary>Reads a database file. A path with no file is an empty database, which <see cref="Save"/> creates.</summary>
    /// <param name="path">The file's path; a symbolic link stands for the file it leads to.</param>
    /// <param name="clock">The session's clock.</param>
    /// <param name="files">The file system.</param>
    /// <returns>The open database. No file is left open.</returns>
    /// <exception cref="SqlException">
    /// The file cannot be opened (<c>unable to open database file</c>), another program has a transaction unfinished in it
    /// or changed it while it was read, or <see cref="SqliteDatabaseReader"/> refuses it.
    /// </exception>
    public static SqliteDatabaseFile Open(string path, TimeProvider clock, ISqliteFileStore files)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(files);
        try
        {
            string fullPath = files.ResolvePath(path);
            SqliteUnfinishedTransaction.RequireNone(files, path, fullPath);
            using Stream? file = files.OpenRead(fullPath);
            if (file is null)
            {
                return new SqliteDatabaseFile(path, fullPath, files, new SqliteDatabase(new SqlSession(clock), []), null);
            }

            // Before the reader: a change made while it reads must show as one when the database is saved.
            SqliteFileContents stored = SqliteFileContents.Of(file);
            SqliteDatabase database = SqliteDatabaseReader.Read(file, clock);

            // A transaction that began while the file was read has left its journal, or has ended and changed the file.
            SqliteUnfinishedTransaction.RequireNone(files, path, fullPath);
            if (!SqliteFileContents.Of(file).IsSameAs(stored))
            {
                throw new SqlException("another program changed the database while it was read");
            }

            return new SqliteDatabaseFile(path, fullPath, files, database, stored);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            throw new SqlException("unable to open database file", error);
        }
    }

    /// <summary>
    /// Replaces the database file with the session's contents, or creates it. When this throws, the database file is byte for
    /// byte what it was, and the new file beside it has been deleted.
    /// </summary>
    /// <exception cref="InvalidOperationException">The session has a transaction open; commit it or roll it back first.</exception>
    /// <exception cref="SqlException">
    /// The file cannot be written, has changed since it was read, or has a transaction unfinished in it; or it holds
    /// something the session does not, which would be lost; or the session holds something no file could. The message says
    /// which.
    /// </exception>
    public void Save()
    {
        if (Session.IsInTransaction)
        {
            throw new InvalidOperationException("The session has a transaction open; commit it or roll it back before saving.");
        }

        try
        {
            RequireNothingLost();
            RequireReplaceable();
            WriteBesideAndMove();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or SqlException)
        {
            throw new SqlException($"cannot save database {path}: {error.Message}", error);
        }
    }

    private void RequireNothingLost()
    {
        if (database.NotLoaded.Count > 0)
        {
            string lost = string.Join(", ", database.NotLoaded.Select(entry => $"{entry.Type} {entry.Name}"));
            throw new SqlException($"saving it would lose what Snip cannot write yet: {lost}");
        }
    }

    private void RequireReplaceable()
    {
        SqliteUnfinishedTransaction.RequireNone(files, givenPath, path);
        using Stream? file = files.OpenToReplace(path);
        SqliteFileContents? current = file is null ? null : SqliteFileContents.Of(file);
        if (!IsStored(current))
        {
            throw new SqlException("another program has changed it since it was read");
        }
    }

    private bool IsStored(SqliteFileContents? current) => (current, stored) switch
    {
        (null, null) => true,
        (not null, not null) => current.IsSameAs(stored),
        _ => false,
    };

    private void WriteBesideAndMove()
    {
        // In the database's own directory, so that the move is a rename on one volume.
        string temporaryPath = $"{path}-snip-{Guid.NewGuid():N}.tmp";
        Stream temporaryFile = files.CreateNew(temporaryPath);
        try
        {
            SqliteFileContents written;
            using (temporaryFile)
            {
                written = Write(temporaryPath, temporaryFile);
            }

            // Again, as writing may have taken a while.
            RequireReplaceable();
            files.Move(temporaryPath, path, replaceExisting: stored is not null);
            stored = written;
        }
        catch
        {
            DeleteIfPossible(temporaryPath);
            throw;
        }
    }

    private SqliteFileContents Write(string temporaryPath, Stream temporaryFile)
    {
        // Before any content is written, so that nobody can read it here who could not read the database.
        if (stored is not null)
        {
            files.CopyAccess(path, temporaryPath);
        }

        SqliteDatabaseWriter.Write(Session.Catalogue, SqliteFileSettings.KeptFrom(stored?.Header), temporaryFile);
        files.FlushToDisk(temporaryFile);
        return SqliteFileContents.Of(temporaryFile);
    }

    // What went wrong first is what the caller needs to hear; a file that stays behind harms nothing.
    private void DeleteIfPossible(string temporaryPath)
    {
        try
        {
            files.Delete(temporaryPath);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
        }
    }
}

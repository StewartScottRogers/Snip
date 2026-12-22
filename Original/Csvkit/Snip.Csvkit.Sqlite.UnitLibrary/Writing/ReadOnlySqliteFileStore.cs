using Snip.Csvkit.Sql;

namespace Snip.Csvkit.Sqlite.Writing;

/// <summary>
/// Database files that are read and never created or changed: every operation that would is refused before it touches the
/// file system. Databases in memory need no store and are not limited.
/// </summary>
/// <param name="files">The file system read from.</param>
public sealed class ReadOnlySqliteFileStore(ISqliteFileStore files) : ISqliteFileStore
{
    // SQLite's own text for SQLITE_READONLY, then Snip's reason.
    private const string Refusal = "attempt to write a readonly database: database files may be read here, not created or changed";

    /// <inheritdoc/>
    public string ResolvePath(string path) => files.ResolvePath(path);

    /// <inheritdoc/>
    public Stream? OpenRead(string path) => files.OpenRead(path);

    /// <inheritdoc/>
    /// <exception cref="SqlException">Always.</exception>
    public Stream? OpenToReplace(string path) => throw new SqlException(Refusal);

    /// <inheritdoc/>
    /// <exception cref="SqlException">Always.</exception>
    public Stream CreateNew(string path) => throw new SqlException(Refusal);

    /// <inheritdoc/>
    /// <exception cref="SqlException">Always.</exception>
    public void CopyAccess(string source, string target) => throw new SqlException(Refusal);

    /// <inheritdoc/>
    /// <exception cref="SqlException">Always.</exception>
    public void FlushToDisk(Stream file) => throw new SqlException(Refusal);

    /// <inheritdoc/>
    /// <exception cref="SqlException">Always.</exception>
    public void Move(string source, string target, bool replaceExisting) => throw new SqlException(Refusal);

    /// <inheritdoc/>
    /// <exception cref="SqlException">Always.</exception>
    public void Delete(string path) => throw new SqlException(Refusal);
}

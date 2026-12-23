namespace Snip.Csvkit.Sqlite.Writing;

/// <summary>
/// What <see cref="SqliteDatabaseFile"/> asks of the file system. Failures are the <see cref="IOException"/> and
/// <see cref="UnauthorizedAccessException"/> that <c>System.IO</c> throws.
/// </summary>
public interface ISqliteFileStore
{
    /// <summary>The full path of the file a path names, following symbolic links, whether or not the file exists.</summary>
    /// <param name="path">The path as written.</param>
    /// <returns>The full path.</returns>
    string ResolvePath(string path);

    /// <summary>
    /// Opens a file for reading, whoever else has it open. Fails at once, and never waits, for a named pipe or a device whose
    /// contents have no length.
    /// </summary>
    /// <param name="path">The full path.</param>
    /// <returns>The file, or null when there is none of that name.</returns>
    Stream? OpenRead(string path);

    /// <summary>
    /// Opens a file for reading before it is replaced. Fails when it may not be written, or when the platform can tell that
    /// another program has it open for writing; while it is open, no other may.
    /// </summary>
    /// <param name="path">The full path.</param>
    /// <returns>The file, or null when there is none of that name.</returns>
    Stream? OpenToReplace(string path);

    /// <summary>Creates a file that must not exist yet, for writing and reading.</summary>
    /// <param name="path">The full path.</param>
    /// <returns>The empty file.</returns>
    Stream CreateNew(string path);

    /// <summary>Gives one file the access permissions of another.</summary>
    /// <param name="source">The file that has them.</param>
    /// <param name="target">The file to give them to.</param>
    void CopyAccess(string source, string target);

    /// <summary>Returns once everything written to the file is on the disk itself, past every cache of the system's.</summary>
    /// <param name="file">A file <see cref="CreateNew"/> made.</param>
    void FlushToDisk(Stream file);

    /// <summary>Renames a file within its directory, in one step: whatever happens, the target is the old file or the new one.</summary>
    /// <param name="source">The file to rename.</param>
    /// <param name="target">Its new path.</param>
    /// <param name="replaceExisting">Whether a file already there is replaced; when false, one there is an error.</param>
    void Move(string source, string target, bool replaceExisting);

    /// <summary>Deletes a file.</summary>
    /// <param name="path">The full path.</param>
    void Delete(string path);
}

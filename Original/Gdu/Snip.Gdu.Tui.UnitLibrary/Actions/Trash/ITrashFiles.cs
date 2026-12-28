namespace Snip.Gdu.Tui.Actions.Trash;

/// <summary>
/// The disk as the FreeDesktop trash needs it, on Linux. Every path is absolute or relative to the working directory, and
/// names directories with <c>/</c>. A call gives 0 or the system's error number, which <see cref="Reason"/> words.
/// </summary>
internal interface ITrashFiles
{
    /// <summary>Tells whether there is a directory at a path, following links.</summary>
    /// <param name="path">The path.</param>
    /// <param name="isDirectory">Whether what is there is a directory.</param>
    int FindDirectory(string path, out bool isDirectory);

    /// <summary>Looks at what is at a path, without following a link there.</summary>
    /// <param name="path">The path.</param>
    /// <param name="entry">What is there, when the result is 0.</param>
    int Look(string path, out TrashEntry entry);

    /// <summary>Makes one directory, which must not be there yet.</summary>
    /// <param name="path">The path.</param>
    /// <param name="permissions">Its permission bits, less the process's mask.</param>
    int MakeDirectory(string path, int permissions);

    /// <summary>Writes a new file only its user can read, which must not be there yet; one half written is removed.</summary>
    /// <param name="path">The path.</param>
    /// <param name="content">Its bytes.</param>
    int CreateFile(string path, byte[] content);

    /// <summary>Renames without replacing what is at the new path.</summary>
    /// <param name="from">The old path.</param>
    /// <param name="to">The new path.</param>
    int Rename(string from, string to);

    /// <summary>Copies a file to a path where nothing is; one half copied is removed.</summary>
    /// <param name="from">The file.</param>
    /// <param name="to">The copy.</param>
    /// <param name="permissions">The copy's permission bits, less the process's mask.</param>
    int CopyFile(string from, string to, int permissions);

    /// <summary>Makes a link with the same text as another, at a path where nothing is.</summary>
    /// <param name="from">The link.</param>
    /// <param name="to">The copy.</param>
    int CopyLink(string from, string to);

    /// <summary>Lists the names in a directory.</summary>
    /// <param name="directory">The directory.</param>
    /// <param name="names">The names, when the result is 0.</param>
    int ListNames(string directory, out IReadOnlyList<string> names);

    /// <summary>Removes one entry: a file, a link itself, or a directory with nothing in it.</summary>
    /// <param name="path">The path.</param>
    /// <param name="isDirectory">Whether it is a directory and not a link.</param>
    int Remove(string path, bool isDirectory);

    /// <summary>Words an error number as Go does.</summary>
    /// <param name="error">The number.</param>
    string Reason(int error);
}

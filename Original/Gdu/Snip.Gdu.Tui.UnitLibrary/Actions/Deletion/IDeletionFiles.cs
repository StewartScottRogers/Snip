namespace Snip.Gdu.Tui.Actions.Deletion;

/// <summary>The disk as deleting needs it. A failure is given as the reason Go words, not thrown. Every path is absolute.</summary>
internal interface IDeletionFiles
{
    /// <summary>Gets a value indicating whether paths and errors are those of Windows.</summary>
    bool IsWindows { get; }

    /// <summary>Gets the separator between the names of a path.</summary>
    char DirectorySeparator { get; }

    /// <summary>Tells what is at a path, without following a link there.</summary>
    /// <param name="path">The path.</param>
    DiskEntryKind KindOf(string path);

    /// <summary>Lists the names in a directory.</summary>
    /// <param name="directory">The directory.</param>
    /// <param name="failure">Why not all could be listed, or <see langword="null"/>.</param>
    IReadOnlyList<string> ListNames(string directory, out string? failure);

    /// <summary>Deletes one entry: a file, a read-only one too, a link itself, or a directory with nothing in it.</summary>
    /// <param name="path">The path.</param>
    /// <param name="isDirectory">Whether it is a directory and not a link.</param>
    /// <returns>Why it is still there, or <see langword="null"/> when it is gone, or was before.</returns>
    string? DeleteEntry(string path, bool isDirectory);

    /// <summary>Tries to look at a file as Go does before it empties one: on Windows by opening it for reading.</summary>
    /// <param name="path">The file.</param>
    /// <returns>Why it cannot be looked at, or <see langword="null"/>.</returns>
    string? LookAt(string path);

    /// <summary>Truncates a file to 0 bytes.</summary>
    /// <param name="path">The file.</param>
    /// <returns>Why it could not be, or <see langword="null"/>.</returns>
    string? Truncate(string path);
}

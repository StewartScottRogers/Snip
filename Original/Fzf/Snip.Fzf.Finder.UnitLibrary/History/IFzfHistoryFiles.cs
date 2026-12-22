namespace Snip.Fzf.Finder.History;

/// <summary>The disk as <see cref="FzfHistory"/> uses it.</summary>
internal interface IFzfHistoryFiles
{
    /// <summary>Reads a whole file.</summary>
    /// <param name="path">The path as <c>--history</c> gives it.</param>
    /// <returns>The bytes, or <see langword="null"/> when there is no such file.</returns>
    /// <exception cref="FzfHistoryException">The file cannot be read.</exception>
    byte[]? Read(string path);

    /// <summary>Replaces a file's contents, creating a missing file that only its owner can read and write.</summary>
    /// <param name="path">The path as <c>--history</c> gives it.</param>
    /// <param name="contents">The new contents.</param>
    /// <exception cref="FzfHistoryException">The file cannot be written.</exception>
    void Write(string path, byte[] contents);
}

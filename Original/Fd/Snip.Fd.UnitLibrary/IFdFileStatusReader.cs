namespace Snip.Fd;

/// <summary>Reads from the disk what the result colours need to know about a file or directory, always by its full path.</summary>
internal interface IFdFileStatusReader
{
    /// <summary>Reads what kind of entry <paramref name="path"/> is and its permission bits.</summary>
    /// <param name="path">A full path that leads to no link.</param>
    /// <returns>The status, or <see langword="null"/> when it cannot be read.</returns>
    FdFileStatus? Read(string path);

    /// <summary>Reads how many hard links the file at <paramref name="path"/> has.</summary>
    /// <param name="path">A full path that leads to no link.</param>
    /// <returns>The count, or 1 when it cannot be read.</returns>
    long ReadHardLinkCount(string path);
}

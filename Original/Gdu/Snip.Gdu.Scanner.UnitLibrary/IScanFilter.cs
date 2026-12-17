namespace Snip.Gdu.Scanner;

/// <summary>Decides which entries the scan keeps: the seam gdu's ignore, type, size and age filters plug into.</summary>
public interface IScanFilter
{
    /// <summary>Decides whether a directory below a root is scanned; one left out is not in the tree at all.</summary>
    /// <param name="directory">The directory.</param>
    /// <returns><see langword="true"/> to scan it.</returns>
    bool IncludesDirectory(ScanEntry directory);

    /// <summary>Decides whether a file (anything but a directory) is counted.</summary>
    /// <param name="file">The file.</param>
    /// <returns><see langword="true"/> to count it.</returns>
    bool IncludesFile(ScanEntry file);
}

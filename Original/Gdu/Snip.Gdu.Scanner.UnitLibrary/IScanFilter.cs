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

    /// <summary>Decides from its name alone whether a file may be counted: gdu asks this before it follows a symbolic link, so a broken link left out by its name is not reported.</summary>
    /// <param name="file">The file, not followed.</param>
    /// <returns><see langword="false"/> when the name alone leaves it out.</returns>
    bool MayIncludeByName(ScanEntry file) => true;

    /// <summary>Gets a value indicating whether files are filtered (gdu's <c>FilteringFiles</c>: a type, time or minimum size filter), which turns on gdu's rule that a directory holding only empty directories counts as empty.</summary>
    bool FiltersFiles => false;

    /// <summary>Gets a value indicating whether a directory below a root holding no kept file at any depth is left out of the tree, as gdu's <c>--min-size</c> does.</summary>
    bool HidesDirectoriesWithoutFiles => false;

    /// <summary>Gets what tells that the user has stopped the scan, keeping what it found: an archive not read whole by then stays a file.</summary>
    CancellationToken Stopped => CancellationToken.None;
}

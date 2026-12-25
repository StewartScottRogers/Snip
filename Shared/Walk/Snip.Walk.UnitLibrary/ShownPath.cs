namespace Snip.Walk;

/// <summary>Writes the path of an entry as the user reads it: the search root as it was given, with the names below it joined on.</summary>
public static class ShownPath
{
    /// <summary>
    /// Joins a path below a directory to the directory's own. On Windows a bare drive such as <c>Z:</c> is the drive's current folder and
    /// <c>Z:\</c> its root, so nothing is put after the drive: a separator there would name another file.
    /// </summary>
    /// <param name="directory">The directory's path, as it is shown.</param>
    /// <param name="below">The path below it, without a separator before it.</param>
    /// <returns>The joined path.</returns>
    public static string Join(string directory, string below)
    {
        ArgumentNullException.ThrowIfNull(directory);
        return directory.Length == 2 && ListedPath.IsRelativeToADrive(directory) ? directory + below : Path.Join(directory, below);
    }
}

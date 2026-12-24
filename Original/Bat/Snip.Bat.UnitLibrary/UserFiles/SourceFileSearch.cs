namespace Snip.Bat.UserFiles;

/// <summary>Finds the files of one extension in a directory and those below it. Links are followed, as bat follows them, so the search has
/// limits: a link that leads back up would otherwise never end.</summary>
/// <param name="extension">The extension, with its dot.</param>
/// <param name="comparison">How the extension is compared.</param>
internal sealed class SourceFileSearch(string extension, StringComparison comparison)
{
    private const int DeepestDirectory = 32;
    private const int MostEntries = 10_000;
    private const int MostFiles = 1000;

    private readonly List<string> paths = [];
    private int entries;

    /// <summary>Searches.</summary>
    /// <param name="directory">The directory.</param>
    /// <returns>The files' paths.</returns>
    /// <exception cref="InvalidDataException">A limit is passed.</exception>
    public IReadOnlyList<string> In(string directory)
    {
        Search(directory, 1);
        return paths;
    }

    private void Search(string directory, int depth)
    {
        if (depth > DeepestDirectory)
        {
            throw new InvalidDataException($"'{directory}' is more than {DeepestDirectory} directories down, or a link leads back up");
        }

        foreach (FileSystemInfo entry in new DirectoryInfo(directory).EnumerateFileSystemInfos().OrderBy(entry => entry.Name, StringComparer.Ordinal))
        {
            Take(entry, Path.Combine(directory, entry.Name), depth);
        }
    }

    private void Take(FileSystemInfo entry, string path, int depth)
    {
        if (++entries > MostEntries)
        {
            throw new InvalidDataException($"there are more than {MostEntries} files and directories");
        }

        if (entry is DirectoryInfo)
        {
            Search(path, depth + 1);
        }
        else if (HasExtension(entry.Name))
        {
            Add(path);
        }
    }

    private bool HasExtension(string name) => name.Length > extension.Length && name.EndsWith(extension, comparison);

    private void Add(string path)
    {
        paths.Add(path);
        if (paths.Count > MostFiles)
        {
            throw new InvalidDataException($"there are more than {MostFiles} '{extension}' files");
        }
    }
}

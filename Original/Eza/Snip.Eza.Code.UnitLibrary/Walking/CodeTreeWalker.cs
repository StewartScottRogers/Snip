using Snip.Eza.Code.Counting;
using Snip.Eza.Metadata;
using Snip.Eza.Metadata.Reading;
using Snip.UnixPaths;

namespace Snip.Eza.Code.Walking;

/// <summary>
/// Finds the files eza 0.23.5 counts below a path, measured from the pinned binary. A file is itself, whatever git says
/// of it. A directory is walked to the bottom, whatever the listing options say: names starting with <c>.</c> are always
/// left out (Windows' hidden attribute is not looked at), as is what git ignores; a directory that cannot be read is
/// passed over. A symbolic link is never followed.
/// </summary>
/// <param name="metadata">Tells files, directories and links apart.</param>
/// <param name="files">Counts the files.</param>
/// <param name="readEnvironmentVariable">Reads the variables that say where git's own configuration is.</param>
/// <param name="windows">Whether git's ignore files are matched as eza's Windows build matches them.</param>
/// <param name="cancellation">Looked at before each entry of a directory.</param>
internal sealed class CodeTreeWalker(IEntryMetadataReader metadata, CodeFileReader files, Func<string, string?> readEnvironmentVariable, bool windows, CancellationToken cancellation = default)
{
    /// <summary>Counts what is at or below a path.</summary>
    /// <param name="path">The path, as given.</param>
    /// <returns>The files eza counts.</returns>
    /// <exception cref="OperationCanceledException">The run was cancelled.</exception>
    public IReadOnlyList<CountedFile> Walk(string path)
    {
        List<CountedFile> counted = [];
        if (KindOf(path) == EntryKind.Directory)
        {
            string directory = PathFiles.FullPath(path);
            WalkDirectory(directory, HasBytesDotNetWouldChange(directory) ? null : GitIgnoredPaths.Open(directory, readEnvironmentVariable, windows), counted);
        }
        else
        {
            AddFile(path, counted);
        }

        return counted;
    }

    // .NET, which reads the ignore files, would read those of the directory named with U+FFFD.
    private bool HasBytesDotNetWouldChange(string directory) => !windows && PathBytes.HasByteOutsideUtf8(directory);

    private static string[] Entries(string directory)
    {
        try
        {
            return PathFiles.EntriesOf(directory);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    private void WalkDirectory(string directory, GitIgnoredPaths? ignored, List<CountedFile> counted)
    {
        foreach (string entry in Entries(directory).Where(entry => !Path.GetFileName(entry).StartsWith('.')))
        {
            cancellation.ThrowIfCancellationRequested();
            bool isDirectory = KindOf(entry) == EntryKind.Directory;
            if (ignored?.IsIgnored(entry, isDirectory) == true)
            {
                continue;
            }

            if (isDirectory)
            {
                WalkDirectory(entry, ignored, counted);
            }
            else
            {
                AddFile(entry, counted);
            }
        }
    }

    private void AddFile(string path, List<CountedFile> counted)
    {
        if (files.Count(path) is { } file)
        {
            counted.Add(file);
        }
    }

    private EntryKind? KindOf(string path)
    {
        try
        {
            return metadata.Read(path).Kind;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}

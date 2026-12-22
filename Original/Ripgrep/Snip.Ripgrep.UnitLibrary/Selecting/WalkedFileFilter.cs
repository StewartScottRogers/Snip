using Snip.Ripgrep.Searching;
using Snip.Walk;

namespace Snip.Ripgrep.Selecting;

/// <summary>Leaves out walked files that rg does not search although no ignore rule skips them. Files named on the command line are never tested.</summary>
/// <param name="followsLinks">Whether links are followed (<c>-L</c>); otherwise they are left out.</param>
/// <param name="maxFileSize">The <c>--max-filesize</c> limit in bytes; null for none.</param>
/// <param name="outputFile">The file standard output is redirected to, which rg does not search; null when there is none.</param>
/// <param name="identify">Finds which file a path leads to.</param>
/// <param name="isRegularFile">Whether a path leads to a regular file: reading a named pipe could wait for ever.</param>
internal sealed class WalkedFileFilter(bool followsLinks, ulong? maxFileSize, FileIdentity? outputFile, Func<string, FileIdentity> identify, Func<string, bool> isRegularFile)
{
    /// <summary>Whether rg searches the file.</summary>
    /// <param name="entry">A walked entry that is not a directory.</param>
    public bool Accepts(WalkEntry entry) =>
        (followsLinks || !entry.IsLink) && isRegularFile(entry.FullPath) && !IsOutput(entry.FullPath) && !IsTooLarge(entry.FullPath);

    private bool IsOutput(string path) => outputFile is FileIdentity output && Ask(() => identify(path) == output);

    private bool IsTooLarge(string path) => maxFileSize is ulong limit && Ask(() => (ulong)LengthOf(path) > limit);

    // An open file has the length of what a link leads to, not of the link.
    private static long LengthOf(string path)
    {
        using FileStream file = FileSearcher.OpenFile(path);
        return file.Length;
    }

    // A file that cannot be asked about is searched, so that the search reports why it cannot be read.
    private static bool Ask(Func<bool> question)
    {
        try
        {
            return question();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}

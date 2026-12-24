using System.Globalization;
using System.Text;
using Snip.Ripgrep.Logging;
using Snip.Ripgrep.Searching;
using Snip.Walk;

namespace Snip.Ripgrep.Selecting;

/// <summary>Leaves out walked files that rg does not search although no ignore rule skips them. Files named on the command line are never tested.</summary>
/// <param name="followsLinks">Whether links are followed (<c>-L</c>); otherwise they are left out.</param>
/// <param name="maxFileSize">The <c>--max-filesize</c> limit in bytes; null for none.</param>
/// <param name="outputFile">The file standard output is redirected to, which rg does not search; null when there is none.</param>
/// <param name="identify">Finds which file a path leads to.</param>
/// <param name="isRegularFile">Whether a path leads to a regular file: reading a named pipe could wait for ever.</param>
/// <param name="isWindows">Whether links have no length of their own, as on Windows; elsewhere it is that of the path they hold.</param>
internal sealed class WalkedFileFilter(bool followsLinks, ulong? maxFileSize, FileIdentity? outputFile, Func<string, FileIdentity> identify, Func<string, bool> isRegularFile, bool isWindows)
{
    /// <summary>Whether rg searches the file.</summary>
    /// <param name="entry">A walked entry that is not a directory.</param>
    public bool Accepts(WalkEntry entry) => IsFile(entry) && !IsOutput(entry.FullPath) && !IsTooLarge(entry.FullPath);

    /// <summary>Logs why rg does not search a file that <see cref="Accepts"/> refused. rg says nothing of standard output's file, nor of a link to a directory.</summary>
    /// <param name="log">The log.</param>
    /// <param name="entry">The entry.</param>
    /// <param name="shownPath">The entry as rg names it.</param>
    public void Explain(RipgrepLog log, WalkEntry entry, string shownPath)
    {
        if (IsOutput(entry.FullPath))
        {
            return;
        }

        // A regular file that is refused is too large.
        long length = IsFile(entry) ? LengthOf(entry.FullPath) : LengthOfOther(entry);
        if ((ulong)length > maxFileSize.GetValueOrDefault(ulong.MaxValue))
        {
            log.Write(LogSource.TooLarge, string.Create(CultureInfo.InvariantCulture, $"ignoring {shownPath}: {length} bytes"));
        }
        else if (!Directory.Exists(entry.FullPath))
        {
            // rg goes on with its Rust values for the file's type and metadata, times included (ADR-0322).
            log.Write(LogSource.NotAFile, $"ignoring {shownPath}: failed to pass haystack filter");
        }
    }

    private bool IsFile(WalkEntry entry) => (followsLinks || !entry.IsLink) && isRegularFile(entry.FullPath);

    private bool IsOutput(string path) => outputFile is FileIdentity output && Ask(() => identify(path) == output);

    private bool IsTooLarge(string path) => maxFileSize is ulong limit && Ask(() => (ulong)LengthOf(path) > limit);

    // An open file has the length of what a link leads to, not of the link.
    private static long LengthOf(string path)
    {
        using FileStream file = FileSearcher.OpenFile(path);
        return file.Length;
    }

    // Only a link that is not followed has a length: a named pipe or a device has none.
    private long LengthOfOther(WalkEntry entry) =>
        isWindows || followsLinks || new FileInfo(entry.FullPath).LinkTarget is not string target ? 0 : Encoding.UTF8.GetByteCount(target);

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

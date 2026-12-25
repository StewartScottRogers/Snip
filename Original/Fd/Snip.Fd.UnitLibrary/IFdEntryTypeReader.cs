using Snip.Fd.Filters;

namespace Snip.Fd;

/// <summary>Reads from the disk what fd's <c>-t</c> needs to know about an entry. No file, pipe or device is opened to read from it.</summary>
internal interface IFdEntryTypeReader
{
    /// <summary>Gives a reader for one search. It may remember what it read, which a later search must not see.</summary>
    /// <returns>The reader.</returns>
    IFdEntryTypeReader ForOneSearch();

    /// <summary>Tells a regular file from a pipe, a socket and a device.</summary>
    /// <param name="path">The full path of an entry that is no directory and, unless links are followed, no link.</param>
    /// <returns>What the path leads to; a file when nothing tells.</returns>
    EntryKind ReadKind(string path);

    /// <summary>Whether fd counts an entry executable for the user who runs it. A link is judged by what it leads to.</summary>
    /// <param name="path">The entry's full path.</param>
    /// <param name="mayLeadToDirectory">Whether the entry is a directory or a link; anything else is known to be no directory.</param>
    bool IsExecutable(string path, bool mayLeadToDirectory);
}

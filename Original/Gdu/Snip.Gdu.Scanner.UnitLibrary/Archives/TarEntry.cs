namespace Snip.Gdu.Scanner.Archives;

/// <summary>One entry of a tar file.</summary>
/// <param name="Type">Its type, one of <see cref="TarEntryType"/> or another the format or a writer defines.</param>
/// <param name="Path">Its path in the archive.</param>
/// <param name="Size">Its size when extracted, holes included.</param>
/// <param name="ModificationTime">Its modification time.</param>
internal sealed record TarEntry(char Type, string Path, long Size, DateTimeOffset ModificationTime);

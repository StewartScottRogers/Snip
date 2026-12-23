namespace Snip.Gdu.Scanner.Archives;

/// <summary>
/// What one archive may ask for before it is counted as the file it is (ADR-0215). A few kilobytes of a crafted archive
/// can name millions of entries, or directories nested deep enough to exhaust the stack.
/// </summary>
internal sealed record ArchiveLimits
{
    /// <summary>Gets how many entries are read at most, gdu's own limit.</summary>
    public int Entries { get; init; } = 1_000_000;

    /// <summary>Gets how many directories an entry may lie below inside its archive. gdu has no such limit.</summary>
    public int Levels { get; init; } = 1_000;

    /// <summary>Gets how many characters the paths of all items may hold together, each item counting <see cref="CharactersPerItem"/> more. gdu has no such limit.</summary>
    public long PathCharacters { get; init; } = 400_000_000;

    /// <summary>What an item takes beside its path, in characters.</summary>
    public const int CharactersPerItem = 100;
}

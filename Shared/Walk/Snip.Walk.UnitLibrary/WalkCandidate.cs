namespace Snip.Walk;

/// <summary>A search root, or an entry listed in a directory, that the walk has not looked at yet.</summary>
/// <param name="Path">The path as a visitor sees it.</param>
/// <param name="Listed">How its directory lists it, or null for a search root.</param>
/// <param name="Parent">The directory that lists it, or null for a search root.</param>
internal readonly record struct WalkCandidate(string Path, DirectoryItem? Listed, WalkedDirectory? Parent)
{
    /// <summary>How far below its search root it is.</summary>
    public int Depth => Parent is null ? 0 : Parent.Entry.Depth + 1;
}

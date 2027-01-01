namespace Snip.Gdu.Tui.Actions.Trash;

/// <summary>What came of moving an item to the trash.</summary>
/// <param name="Moved">Whether the item left its place: a trash command may succeed and leave it.</param>
/// <param name="Failure">Why it could not be moved, or <see langword="null"/>.</param>
internal sealed record TrashResult(bool Moved, string? Failure)
{
    /// <summary>The result of a move that failed.</summary>
    /// <param name="failure">Why.</param>
    public static TrashResult Failed(string failure) => new(false, failure);
}

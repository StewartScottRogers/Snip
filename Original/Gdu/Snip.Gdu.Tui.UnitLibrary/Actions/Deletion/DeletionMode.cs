namespace Snip.Gdu.Tui.Actions.Deletion;

/// <summary>What a deletion key does with an item.</summary>
internal enum DeletionMode
{
    /// <summary>Deletes it, a directory with everything in it.</summary>
    Delete,

    /// <summary>Truncates a file to 0 bytes, or deletes everything in a directory and keeps the directory.</summary>
    Empty,

    /// <summary>Moves it to the trash.</summary>
    Trash,
}

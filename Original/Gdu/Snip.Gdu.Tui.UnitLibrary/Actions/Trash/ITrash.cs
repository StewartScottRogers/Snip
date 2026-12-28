namespace Snip.Gdu.Tui.Actions.Trash;

/// <summary>A way to move one item to the trash, as gdu's <c>remove.Trash</c>.</summary>
internal interface ITrash
{
    /// <summary>Moves an item to the trash. It never deletes an item it has not put somewhere else first.</summary>
    /// <param name="path">The item's absolute path. A link there is moved itself.</param>
    /// <param name="name">The item's name.</param>
    TrashResult Move(string path, string name);
}

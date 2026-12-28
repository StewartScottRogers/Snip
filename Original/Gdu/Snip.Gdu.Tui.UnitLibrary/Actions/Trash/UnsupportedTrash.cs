namespace Snip.Gdu.Tui.Actions.Trash;

/// <summary>Where gdu has no trash, as on Windows: nothing is touched.</summary>
/// <param name="reason">gdu's words for it.</param>
internal sealed class UnsupportedTrash(string reason) : ITrash
{
    /// <inheritdoc/>
    public TrashResult Move(string path, string name) => TrashResult.Failed(reason);
}

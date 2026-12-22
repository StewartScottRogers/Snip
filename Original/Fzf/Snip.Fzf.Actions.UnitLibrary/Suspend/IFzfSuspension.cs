namespace Snip.Fzf.Actions.Suspend;

/// <summary>Stops the finder for the shell's job control, as <c>ctrl-z</c> does off Windows.</summary>
public interface IFzfSuspension
{
    /// <summary>
    /// Leaves the zoom, clears the screen, gives the terminal back and stops the finder's process group with <c>SIGTSTP</c>. Once
    /// the shell continues it (<c>fg</c>), takes the terminal again and draws every section; the query, cursor and marks are kept.
    /// </summary>
    /// <param name="cancellationToken">Cancelled when the finder is interrupted.</param>
    /// <returns>A task that ends when the finder has the terminal again.</returns>
    ValueTask SuspendAsync(CancellationToken cancellationToken);
}

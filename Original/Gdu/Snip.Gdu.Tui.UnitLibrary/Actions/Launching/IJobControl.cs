namespace Snip.Gdu.Tui.Actions.Launching;

/// <summary>Stops this process as a shell's Ctrl+Z does.</summary>
internal interface IJobControl
{
    /// <summary>Stops the process, and returns once it has been continued.</summary>
    /// <returns>Why it could not be stopped, or <see langword="null"/>.</returns>
    string? Stop();
}

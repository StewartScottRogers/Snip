namespace Snip.Fzf.Process.Templates;

/// <summary>
/// A command template with its placeholders replaced, and the temporary files its <c>f</c> flags wrote.
/// Disposing it deletes those files, as fzf does once the command ends (fzf keeps them for <c>become</c>).
/// </summary>
public sealed class FzfExpandedCommand : IDisposable
{
    private readonly IFzfTemporaryFileStore store;

    /// <summary>Initializes a new instance of the <see cref="FzfExpandedCommand"/> class.</summary>
    /// <param name="command">The command.</param>
    /// <param name="isRunnable">Whether fzf runs it (see <see cref="IsRunnable"/>).</param>
    /// <param name="temporaryFiles">The files the <c>f</c> flags wrote.</param>
    /// <param name="store">Deletes the files.</param>
    public FzfExpandedCommand(string command, bool isRunnable, IReadOnlyList<string> temporaryFiles, IFzfTemporaryFileStore store)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(temporaryFiles);
        ArgumentNullException.ThrowIfNull(store);
        this.Command = command;
        this.IsRunnable = isRunnable;
        this.TemporaryFiles = temporaryFiles;
        this.store = store;
    }

    /// <summary>Gets the command.</summary>
    public string Command { get; }

    /// <summary>
    /// Gets a value indicating whether fzf runs the command: false when nothing matches and every
    /// placeholder reads only the current item (fzf's <c>buildPlusList</c> is invalid), so <c>execute</c>,
    /// <c>become</c> and the preview do nothing; transforms still run it.
    /// </summary>
    public bool IsRunnable { get; }

    /// <summary>Gets the paths of the files the <c>f</c> flags wrote, in the order written.</summary>
    public IReadOnlyList<string> TemporaryFiles { get; }

    /// <summary>Deletes the temporary files.</summary>
    public void Dispose()
    {
        foreach (string path in this.TemporaryFiles.Where(path => path.Length > 0))
        {
            this.store.Delete(path);
        }
    }
}

using Snip.Fzf.Process.Templates;
using Snip.SideEffects;

namespace Snip.Fzf.Finder.Loop;

/// <summary>
/// Refuses every temporary file while this process's <see cref="SideEffectGate"/> is closed, as in the MCP server (ADR-0187),
/// and otherwise uses <paramref name="files"/>.
/// </summary>
/// <param name="files">Where the files are written.</param>
internal sealed class FzfGatedTemporaryFiles(IFzfTemporaryFileStore files) : IFzfTemporaryFileStore
{
    /// <inheritdoc/>
    public string Create(string content)
    {
        SideEffectGate.ForThisProcess.ThrowIfFileChangeRefused("fzf-temp-*");
        return files.Create(content);
    }

    /// <inheritdoc/>
    public void Delete(string path)
    {
        SideEffectGate.ForThisProcess.ThrowIfFileChangeRefused(path);
        files.Delete(path);
    }
}
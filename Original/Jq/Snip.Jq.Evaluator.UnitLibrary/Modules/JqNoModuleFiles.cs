namespace Snip.Jq.Evaluator.Modules;

/// <summary>A file system with nothing in it, for a compiler given no module library.</summary>
internal sealed class JqNoModuleFiles : IJqModuleFiles
{
    /// <inheritdoc/>
    public bool Exists(string path) => false;

    /// <inheritdoc/>
    public string ResolvePath(string path) => path;

    /// <inheritdoc/>
    public JqModuleFileContent Read(string path) => JqModuleFileContent.FromOpenFailure("No such file or directory");
}

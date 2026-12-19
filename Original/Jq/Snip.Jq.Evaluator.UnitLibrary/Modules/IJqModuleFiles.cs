namespace Snip.Jq.Evaluator.Modules;

/// <summary>
/// The disk access jq-1.8.2's module linker makes (src/linker.c): whether a candidate path exists, its real path, and
/// a module or data file's bytes. The Windows build reads files in text mode (CR LF becomes LF, Ctrl-Z ends the file),
/// so a reader on Windows gives the bytes after that translation.
/// </summary>
public interface IJqModuleFiles
{
    /// <summary>Gets whether something, a file or a directory, is at a path (jq's <c>stat</c> succeeding).</summary>
    /// <param name="path">The path.</param>
    /// <returns>Whether the path exists.</returns>
    bool Exists(string path);

    /// <summary>Resolves a path as jq's <c>jq_realpath</c> does: the full canonical path, or the path unchanged when it cannot be resolved.</summary>
    /// <param name="path">The path.</param>
    /// <returns>The resolved path.</returns>
    string ResolvePath(string path);

    /// <summary>Reads a whole file.</summary>
    /// <param name="path">The path the linker found.</param>
    /// <returns>The file's bytes, or why it could not be opened.</returns>
    JqModuleFileContent Read(string path);
}

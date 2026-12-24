using Snip.ProgramStart;

namespace Snip.Fzf.Process.Running;

/// <summary>
/// Finds the program fzf 0.76.0 starts, or the words it prints when there is none. That is Go's search, except that <c>become</c> says more
/// about a path on Unix. Measured with <c>--with-shell</c>, <c>SHELL</c> and <c>become</c> on Linux and Windows (ADR-0380).
/// </summary>
internal static class FzfProgramSearch
{
    /// <summary>Finds a program.</summary>
    /// <param name="program">Its name or its path.</param>
    /// <param name="files">The system to search.</param>
    /// <returns>The path to start it from, or the reason it cannot start.</returns>
    public static GoProgramLookup Find(string program, ProgramFileSystem files)
    {
        if (files.IsWindows || !files.IsPath(program))
        {
            return new GoProgramSearch(files).Find(program);
        }

        string? reason = files.Look(program) switch
        {
            ProgramFileKind.Missing => $"stat {program}: no such file or directory",
            ProgramFileKind.Directory => "is a directory",
            ProgramFileKind.NotExecutable => "permission denied",
            _ => null,
        };
        return reason is null ? new GoProgramLookup(program, null) : new GoProgramLookup(null, $"exec: \"{program}\": {reason}");
    }
}

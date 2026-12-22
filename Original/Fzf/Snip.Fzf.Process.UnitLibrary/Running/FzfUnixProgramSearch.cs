namespace Snip.Fzf.Process.Running;

/// <summary>
/// Looks a program up as Go's <c>exec.LookPath</c> does on Unix, and says why it cannot start in the words fzf 0.76.0 prints.
/// Measured with <c>--with-shell</c> and <c>become</c> (WSL, 2026-12-21).
/// </summary>
internal static class FzfUnixProgramSearch
{
    /// <summary>Tells why a program cannot start.</summary>
    /// <param name="program">The program: a path when it has a <c>/</c>, else a name to find in the search path.</param>
    /// <param name="searchPath">The value of <c>PATH</c>.</param>
    /// <param name="look">Tells what a path is.</param>
    /// <returns>The reason, or <see langword="null"/> when it can start.</returns>
    public static string? FailureOf(string program, string searchPath, Func<string, FzfProgramFile> look)
    {
        if (!program.Contains('/', StringComparison.Ordinal))
        {
            bool isFound = searchPath.Split(':').Any(directory => look($"{(directory.Length == 0 ? "." : directory)}/{program}") == FzfProgramFile.Executable);
            return isFound ? null : $"exec: \"{program}\": executable file not found in $PATH";
        }

        string? reason = look(program) switch
        {
            FzfProgramFile.Missing => $"stat {program}: no such file or directory",
            FzfProgramFile.Directory => "is a directory",
            FzfProgramFile.NotExecutable => "permission denied",
            _ => null,
        };
        return reason is null ? null : $"exec: \"{program}\": {reason}";
    }
}

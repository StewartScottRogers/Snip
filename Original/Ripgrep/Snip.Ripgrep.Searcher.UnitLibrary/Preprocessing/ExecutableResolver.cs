using Snip.ProgramStart;

namespace Snip.Ripgrep.Searcher.Preprocessing;

/// <summary>
/// Finds the program a child process runs, as ripgrep's <c>resolve_binary</c> does. On Windows a program that is not a fully
/// qualified path is looked for in each <c>PATH</c> directory (empty entries skipped, never the current directory), and a name
/// without an extension also with <c>.com</c> and then <c>.exe</c>. On every other platform the program is given back as it is, and
/// <see cref="RipgrepProcessStart"/> looks for it when it is started, as the system does for ripgrep.
/// </summary>
/// <param name="isWindows">Whether to search <c>PATH</c>, as ripgrep does only on Windows.</param>
/// <param name="searchPath">The <c>PATH</c> environment variable; null when it is not set.</param>
/// <param name="isFile">Whether a path names something that is not a directory.</param>
public sealed class ExecutableResolver(bool isWindows, string? searchPath, Func<string, bool> isFile)
{
    /// <summary>A resolver for this process's platform and <c>PATH</c>.</summary>
    /// <returns>The resolver.</returns>
    public static ExecutableResolver ForCurrentProcess() =>
        new(OperatingSystem.IsWindows(), Environment.GetEnvironmentVariable("PATH"), File.Exists);

    /// <summary>Resolves <paramref name="program"/>.</summary>
    /// <param name="program">The program as given.</param>
    /// <returns>The program to start, or ripgrep's error when it cannot be found.</returns>
    public ExecutableResolution Resolve(string program)
    {
        ArgumentNullException.ThrowIfNull(program);
        if (!isWindows || Path.IsPathFullyQualified(program))
        {
            return ExecutableResolution.Found(program);
        }

        return searchPath is null ? ExecutableResolution.NotFound("system PATH environment variable not found") : FindInDirectories(searchPath, program);
    }

    private ExecutableResolution FindInDirectories(string directories, string program)
    {
        string? found = SearchPath.Split(directories, isWindows: true).Where(directory => directory.Length > 0).Select(directory => FindIn(directory, program)).FirstOrDefault(candidate => candidate is not null);
        return found is null ? ExecutableResolution.NotFound($"{program}: could not find executable in PATH") : ExecutableResolution.Found(found);
    }

    private string? FindIn(string directory, string program)
    {
        string candidate = Join(directory, program);
        string withoutSeparator = candidate.TrimEnd('\\', '/');
        string[] candidates = Path.HasExtension(withoutSeparator) ? [candidate] : [candidate, withoutSeparator + ".com", withoutSeparator + ".exe"];
        return candidates.FirstOrDefault(isFile);
    }

    // As Rust joins them: a program with a drive takes no directory, and one that starts at the root takes only the directory's drive.
    private static string Join(string directory, string program) =>
        program.Length > 1 && program[1] == ':' ? program
        : program.StartsWith('\\') || program.StartsWith('/') ? string.Concat(Path.GetPathRoot(directory.AsSpan()).TrimEnd(@"\/"), program)
        : Path.Join(directory, program);
}

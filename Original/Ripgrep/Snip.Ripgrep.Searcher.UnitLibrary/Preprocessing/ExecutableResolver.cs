namespace Snip.Ripgrep.Searcher.Preprocessing;

/// <summary>
/// Finds the program a child process runs, as ripgrep's <c>resolve_binary</c> does. On Windows a program that is not a fully
/// qualified path is looked for in each <c>PATH</c> directory (empty entries skipped, never the current directory), and a name
/// without an extension also with <c>.com</c> and then <c>.exe</c>. On every other platform the program is used as given.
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

        return searchPath is null ? ExecutableResolution.NotFound("system PATH environment variable not found") : SearchPath(searchPath, program);
    }

    private ExecutableResolution SearchPath(string directories, string program)
    {
        string? found = directories.Split(';').Where(directory => directory.Length > 0).Select(directory => FindIn(directory, program)).FirstOrDefault(candidate => candidate is not null);
        return found is null ? ExecutableResolution.NotFound($"{program}: could not find executable in PATH") : ExecutableResolution.Found(found);
    }

    private string? FindIn(string directory, string program)
    {
        string candidate = Path.Join(directory, program);
        string[] extensions = Path.HasExtension(candidate) ? [string.Empty] : [string.Empty, ".com", ".exe"];
        return extensions.Select(extension => candidate + extension).FirstOrDefault(isFile);
    }
}

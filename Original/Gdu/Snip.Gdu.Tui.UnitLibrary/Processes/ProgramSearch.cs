namespace Snip.Gdu.Tui.Processes;

/// <summary>
/// Finds programs as Go's <c>os/exec</c> does: a name in the directories of <c>PATH</c> only, never in the current one,
/// and on Windows with each extension of <c>PATHEXT</c>.
/// </summary>
/// <param name="isWindows">Whether to follow Windows.</param>
/// <param name="readVariable">Reads an environment variable.</param>
/// <param name="isProgram">Whether a file exists that can be run.</param>
internal sealed class ProgramSearch(bool isWindows, Func<string, string?> readVariable, Func<string, bool> isProgram)
{
    private const string UsualExtensions = ".com;.exe;.bat;.cmd";

    /// <summary>The path to start for a program given as a name or a path.</summary>
    /// <param name="program">The name or path.</param>
    /// <returns>The path; one given is kept when nothing is there, for starting it to fail. <see langword="null"/> for a name not found.</returns>
    public string? Find(string program)
    {
        if (IsPath(program))
        {
            return WithExtension(program) ?? program;
        }

        string[] directories = (readVariable("PATH") ?? string.Empty).Split(isWindows ? ';' : ':');
        return directories.Where(IsAbsolute).Select(directory => WithExtension(Join(directory, program))).FirstOrDefault(path => path is not null);
    }

    /// <summary>Go's text for a name that is not found.</summary>
    /// <param name="name">The name.</param>
    public string NotFoundText(string name) => $"exec: \"{name}\": executable file not found in {(isWindows ? "%PATH%" : "$PATH")}";

    private bool IsPath(string program) => program.Contains('/') || (isWindows && program.AsSpan().ContainsAny('\\', ':'));

    private bool IsAbsolute(string directory) =>
        isWindows ? directory.AsSpan().ContainsAny('\\', ':') : directory.StartsWith('/');

    private string Join(string directory, string name) =>
        directory.TrimEnd('/', isWindows ? '\\' : '/') + (isWindows ? '\\' : '/') + name;

    private string? WithExtension(string path) => Candidates(path).FirstOrDefault(isProgram);

    private IEnumerable<string> Candidates(string path)
    {
        if (!isWindows)
        {
            return [path];
        }

        string extensions = readVariable("PATHEXT") is { Length: > 0 } set ? set : UsualExtensions;
        IEnumerable<string> extended = extensions.Split(';', StringSplitOptions.RemoveEmptyEntries).Select(extension => path + extension.ToLowerInvariant());
        return Path.GetExtension(path).Length > 0 ? extended.Prepend(path) : extended;
    }
}

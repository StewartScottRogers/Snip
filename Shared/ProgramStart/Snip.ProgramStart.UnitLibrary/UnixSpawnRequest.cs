using System.Collections;
using System.Runtime.InteropServices;

namespace Snip.ProgramStart;

/// <summary>
/// What <see cref="UnixSpawn"/> starts: the file, and apart from it the arguments the program sees, from its own name on. A text holds
/// a byte that is not UTF-8 as <see cref="UnixPaths.PathBytes"/> does, and the program gets that byte.
/// </summary>
/// <param name="Path">The program's file. No directory is searched for it; a relative one starts at <see cref="WorkingDirectory"/>.</param>
/// <param name="Arguments">Its arguments, the first of which it takes for its name.</param>
/// <param name="Environment">All its variables, each as <c>name=value</c>.</param>
public sealed record UnixSpawnRequest(string Path, IReadOnlyList<string> Arguments, IReadOnlyList<string> Environment)
{
    // Changes to the directory given first and becomes the program given next.
    private const string ChangeDirectoryScript = "cd -- \"$1\" || exit 126; shift; exec \"$@\"";

    /// <summary>Gets what becomes its standard input, output and error, in that order; <see langword="null"/>, and one left out, is this process's own.</summary>
    public IReadOnlyList<SafeHandle?> Streams { get; init; } = [];

    /// <summary>Gets a value indicating whether all three streams are <c>/dev/null</c>, after <see cref="Streams"/>.</summary>
    public bool StreamsAreNullDevice { get; init; }

    /// <summary>Gets the directory it runs in, or <see langword="null"/> for this process's own.</summary>
    public string? WorkingDirectory { get; init; }

    /// <summary>Gets a value indicating whether it leads a new process group, whose ID is its own.</summary>
    public bool LeadsNewProcessGroup { get; init; }

    /// <summary>Gets a value indicating whether it starts with no signal blocked, and not with what the starting thread blocks.</summary>
    public bool BlocksNoSignal { get; init; }

    /// <summary>Gets a value indicating whether <see cref="SpawnedProgram"/> gives it a pipe to read; <see cref="UnixSpawn"/> makes none.</summary>
    public bool RedirectsInput { get; init; }

    /// <summary>Gets a value indicating whether <see cref="SpawnedProgram"/> gives it a pipe for its output.</summary>
    public bool RedirectsOutput { get; init; }

    /// <summary>Gets a value indicating whether <see cref="SpawnedProgram"/> gives it a pipe for its errors.</summary>
    public bool RedirectsError { get; init; }

    /// <summary>Gets this process's variables, each as <c>name=value</c>, with others set over them.</summary>
    /// <param name="set">The variables set over this process's own.</param>
    /// <returns>All of them.</returns>
    public static IReadOnlyList<string> VariablesOfThisProcess(IEnumerable<KeyValuePair<string, string>>? set = null)
    {
        Dictionary<string, string> variables = System.Environment.GetEnvironmentVariables()
            .Cast<DictionaryEntry>()
            .ToDictionary(variable => (string)variable.Key, variable => $"{variable.Value}", StringComparer.Ordinal);
        foreach ((string name, string value) in set ?? [])
        {
            variables[name] = value;
        }

        return [.. variables.Select(variable => $"{variable.Key}={variable.Value}")];
    }

    /// <summary>Gives the request with a variable set, in place of an earlier one of the name.</summary>
    /// <param name="name">The variable.</param>
    /// <param name="value">Its value.</param>
    /// <returns>The request.</returns>
    public UnixSpawnRequest WithVariable(string name, string value)
    {
        string start = name + "=";
        return this with { Environment = [.. Environment.Where(variable => !variable.StartsWith(start, StringComparison.Ordinal)), start + value] };
    }

    /// <summary>
    /// Gives the request for a C library that cannot start a program in another directory (glibc before 2.29): <c>/bin/sh</c> changes to
    /// <see cref="WorkingDirectory"/> and becomes the program, which then sees <see cref="Path"/> as its name.
    /// </summary>
    /// <returns>The request, which names no directory.</returns>
    public UnixSpawnRequest ThroughShellInItsDirectory()
    {
        // A name without a slash would be looked for in PATH by the shell.
        string path = Path.Contains('/', StringComparison.Ordinal) ? Path : "./" + Path;
        return this with
        {
            Path = "/bin/sh",
            Arguments = ["sh", "-c", ChangeDirectoryScript, "sh", WorkingDirectory ?? ".", path, .. Arguments.Skip(1)],
            WorkingDirectory = null,
        };
    }
}

using System.ComponentModel;
using Snip.ProgramStart;

namespace Snip.Fd.Exec;

/// <summary>
/// Finds the program fd 10.5.2 runs for a name, as measured (ADR-0380). On Windows it is Rust's own search: beside the running program, in
/// Windows' own directories and then in <c>PATH</c>, and a name without a dot is an <c>.exe</c>. Elsewhere it is the C library's search of
/// <c>PATH</c>, where an empty directory is the current one. The current directory is never searched unless <c>PATH</c> names it.
/// </summary>
/// <param name="files">The system to search.</param>
internal sealed class FdProgramSearch(ProgramFileSystem files)
{
    private const int UnixPermissionDenied = 13;

    // The C library's search path when PATH is not set.
    private const string DefaultUnixPath = "/bin:/usr/bin";

    /// <summary>Finds a program.</summary>
    /// <param name="program">Its name or its path.</param>
    /// <returns>The file, or why there is none.</returns>
    public FdProgramLookup Find(string program) => files.IsWindows ? FindOnWindows(program) : FindElsewhere(program);

    /// <summary>fd's words for an error of the operating system, as Rust writes it.</summary>
    /// <param name="error">The system's error number.</param>
    /// <returns>The outcome.</returns>
    public static FdCommandOutcome LaunchFailed(int error) => FdCommandOutcome.LaunchFailed($"{new Win32Exception(error).Message} (os error {error})");

    private FdProgramLookup FindOnWindows(string program)
    {
        if (program.Length == 0 || program[^1] is '\\' or '/')
        {
            return new FdProgramLookup(null, FdCommandOutcome.LaunchFailed("program path has no file name"));
        }

        // Rust takes a directory too, which then cannot be started.
        string? found = WindowsCandidates(program).FirstOrDefault(path => files.Look(path) != ProgramFileKind.Missing);
        return new FdProgramLookup(found, found is null ? FdCommandOutcome.ProgramNotFound() : null);
    }

    private IEnumerable<string> WindowsCandidates(string program)
    {
        if (files.IsPath(program))
        {
            return program.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? [program] : [program + ".exe", program];
        }

        string file = program.Contains('.', StringComparison.Ordinal) ? program : program + ".exe";
        IEnumerable<string> searched = SearchPath.Split(files.ReadVariable("PATH") ?? string.Empty, isWindows: true).Where(directory => directory.Length > 0);
        return searched.Prepend(files.WindowsDirectory).Prepend(files.SystemDirectory).Prepend(files.ApplicationDirectory).Select(directory => files.Join(directory, file));
    }

    // As the C library builds it: an empty directory of PATH gives the name alone, which starts at the current directory.
    private string InDirectory(string directory, string program) => directory.Length == 0 ? program : files.Join(directory, program);

    // A file that may not be executed, or a directory, is passed over for a later one, but remembered as the reason when there is none.
    private FdProgramLookup FindElsewhere(string program)
    {
        string[] candidates = program.Length == 0 ? []
            : files.IsPath(program) ? [program]
            : [.. SearchPath.Split(files.ReadVariable("PATH") ?? DefaultUnixPath, isWindows: false).Select(directory => InDirectory(directory, program))];
        string? found = Array.Find(candidates, path => files.Look(path) == ProgramFileKind.Executable);
        return found is not null ? new FdProgramLookup(found, null)
            : new FdProgramLookup(null, Array.Exists(candidates, path => files.Look(path) != ProgramFileKind.Missing) ? LaunchFailed(UnixPermissionDenied) : FdCommandOutcome.ProgramNotFound());
    }
}

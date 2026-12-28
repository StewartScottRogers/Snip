using System.ComponentModel;
using Snip.ProgramStart;

namespace Snip.Ripgrep.Searcher.Preprocessing;

/// <summary>
/// Turns a command into what is started for it, so that the program rg 16.0.0 would run is the one that runs and
/// <c>cmd.exe</c> runs nothing named in an argument (ADR-0398). Starts nothing.
/// </summary>
internal static class RipgrepProcessStart
{
    private const int FileNotFound = 2;
    private const int InvalidName = 123;
    private const int UnixPermissionDenied = 13;
    private const int UnixNotADirectory = 20;

    // The C library's search path when PATH is not set.
    private const string DefaultUnixPath = "/bin:/usr/bin";

    /// <summary>Finds the program and prepares its start on Linux and macOS, where it sees the name as given (measured on rg 16.0.0).</summary>
    /// <param name="command">The command.</param>
    /// <param name="files">The system to start it on.</param>
    /// <returns>What to start.</returns>
    /// <exception cref="ChildProcessStartException">rg starts nothing for this command.</exception>
    public static UnixSpawnRequest ForUnix(ChildProcessCommand command, ProgramFileSystem files) =>
        new(FindOnUnix(command.Program, files), [command.Program, .. command.Arguments], UnixSpawnRequest.VariablesOfThisProcess()) { BlocksNoSignal = true };

    /// <summary>The operating system's error as Rust writes it.</summary>
    /// <param name="error">The error number.</param>
    /// <returns>The exception to throw.</returns>
    public static ChildProcessStartException SystemError(int error) => new($"{new Win32Exception(error).Message} (os error {error})");

    /// <summary>Finds the program and prepares its start on Windows.</summary>
    /// <param name="command">The command, whose program <see cref="ExecutableResolver"/> has already found.</param>
    /// <param name="files">The system to start it on.</param>
    /// <returns>What to start.</returns>
    /// <exception cref="ChildProcessStartException">rg starts nothing for this command.</exception>
    public static WindowsSpawnRequest ForWindows(ChildProcessCommand command, ProgramFileSystem files)
    {
        if (command.Program.EndsWith('\\') || command.Program.EndsWith('/'))
        {
            throw new ChildProcessStartException("program path has no file name");
        }

        string path = FileRustStarts(command.Program, files);
        if (RustBatchFileCommandLine.IsBatchFile(path))
        {
            return new WindowsSpawnRequest(files.CommandInterpreter, "cmd.exe " + BatchFileArguments(path, files, command.Arguments));
        }

        // A file's name holds no quote, and CreateProcess refuses a path that has one.
        return command.Program.Contains('"')
            ? throw SystemError(InvalidName)
            : new WindowsSpawnRequest(files.FullPath(path), WindowsSpawnTexts.CommandLineOf(command.Program, command.Arguments));
    }

    // For a path that does not end in .exe, the file with .exe behind it when there is one.
    private static string FileRustStarts(string path, ProgramFileSystem files) =>
        !path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && files.Look(path + ".exe") != ProgramFileKind.Missing ? path + ".exe" : path;

    // cmd.exe would read a % in the full path as a variable, also one in the name of the current directory. It takes no \\?\ path.
    private static string BatchFileArguments(string path, ProgramFileSystem files, IReadOnlyList<string> arguments)
    {
        const string VerbatimPrefix = @"\\?\";
        bool isVerbatimWithDrive = path.StartsWith(VerbatimPrefix, StringComparison.Ordinal) && path.AsSpan(VerbatimPrefix.Length).IndexOf(':') == 1;
        string fullPath = isVerbatimWithDrive ? path[VerbatimPrefix.Length..] : files.FullPath(path);
        return fullPath.AsSpan().ContainsAny("\"^%")
            ? throw new ChildProcessStartException("`Command` rejects batch scripts that contain contain `\"`, `^` or `%` or end with `\\`")
            : RustBatchFileCommandLine.ArgumentsFor(fullPath, arguments) ?? throw new ChildProcessStartException("batch file arguments are invalid");
    }

    // The C library's execvp: a file that may not be executed, or a directory, is passed over, but is the reason when there is no other.
    private static string FindOnUnix(string program, ProgramFileSystem files)
    {
        string[] candidates = files.IsPath(program)
            ? [program]
            : [.. SearchPath.Split(files.ReadVariable("PATH") ?? DefaultUnixPath, isWindows: false).Select(directory => directory.Length == 0 ? program : files.Join(directory, program))];
        return Array.Find(candidates, path => files.Look(path) == ProgramFileKind.Executable)
            ?? throw SystemError(UnixErrorFor(candidates, files));
    }

    private static int UnixErrorFor(string[] candidates, ProgramFileSystem files) =>
        Array.Exists(candidates, path => files.Look(path) != ProgramFileKind.Missing) ? UnixPermissionDenied
        : Array.Exists(candidates, path => path.EndsWith('/') && files.Look(path.TrimEnd('/')) != ProgramFileKind.Missing) ? UnixNotADirectory
        : FileNotFound;
}

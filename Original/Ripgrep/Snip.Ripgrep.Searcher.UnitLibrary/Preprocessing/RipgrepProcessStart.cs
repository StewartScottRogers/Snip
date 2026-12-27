using System.ComponentModel;
using System.Diagnostics;
using Snip.ProgramStart;

namespace Snip.Ripgrep.Searcher.Preprocessing;

/// <summary>
/// Turns a command into what <see cref="Process"/> is started with, so that the program rg 16.0.0 would run is the one that runs and
/// <c>cmd.exe</c> runs nothing named in an argument (ADR-0398). Starts nothing.
/// </summary>
internal static class RipgrepProcessStart
{
    private const int FileNotFound = 2;
    private const int UnixPermissionDenied = 13;
    private const int UnixNotADirectory = 20;

    // The C library's search path when PATH is not set.
    private const string DefaultUnixPath = "/bin:/usr/bin";

    /// <summary>Finds the program and prepares its start.</summary>
    /// <param name="command">The command; on Windows <see cref="ExecutableResolver"/> has already found its program.</param>
    /// <param name="files">The system to start it on.</param>
    /// <returns>What to start.</returns>
    /// <exception cref="ChildProcessStartException">rg starts nothing for this command.</exception>
    public static ProcessStartInfo For(ChildProcessCommand command, ProgramFileSystem files) =>
        files.IsWindows
            ? OnWindows(command, files)
            : OnUnix(command, files);

    /// <summary>The operating system's error as Rust writes it.</summary>
    /// <param name="error">The error number.</param>
    /// <returns>The exception to throw.</returns>
    public static ChildProcessStartException SystemError(int error) => new($"{new Win32Exception(error).Message} (os error {error})");

    // .NET writes U+FFFD, the name of another file, for a byte that is not UTF-8, so the shell rebuilds such a command line (ADR-0473).
    private static ProcessStartInfo OnUnix(ChildProcessCommand command, ProgramFileSystem files)
    {
        string name = ProgramStartName.For(command.Program, FindOnUnix(command.Program, files), files);
        IEnumerable<string> commandLine = command.Arguments.Prepend(name);
        return ByteKeepingCommandLine.IsNeededFor(commandLine)
            ? new ProcessStartInfo(ByteKeepingCommandLine.Shell, ByteKeepingCommandLine.ShellArgumentsFor(commandLine))
            : new ProcessStartInfo(name, command.Arguments);
    }

    private static ProcessStartInfo OnWindows(ChildProcessCommand command, ProgramFileSystem files)
    {
        if (command.Program.EndsWith('\\') || command.Program.EndsWith('/'))
        {
            throw new ChildProcessStartException("program path has no file name");
        }

        string path = FileRustStarts(command.Program, files);
        return RustBatchFileCommandLine.IsBatchFile(path)
            ? new ProcessStartInfo(files.CommandInterpreter, BatchFileArguments(path, files, command.Arguments))
            : new ProcessStartInfo(ProgramStartName.For(path, path, files), command.Arguments);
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
            : [.. SearchPath.Split(files.ReadVariable("PATH") ?? DefaultUnixPath, isWindows: false).Select(directory => files.Join(directory, program))];
        return Array.Find(candidates, path => files.Look(path) == ProgramFileKind.Executable)
            ?? throw SystemError(UnixErrorFor(candidates, files));
    }

    private static int UnixErrorFor(string[] candidates, ProgramFileSystem files) =>
        Array.Exists(candidates, path => files.Look(path) != ProgramFileKind.Missing) ? UnixPermissionDenied
        : Array.Exists(candidates, path => path.EndsWith('/') && files.Look(path.TrimEnd('/')) != ProgramFileKind.Missing) ? UnixNotADirectory
        : FileNotFound;
}

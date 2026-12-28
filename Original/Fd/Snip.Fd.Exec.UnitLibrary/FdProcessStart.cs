using System.Diagnostics;
using Snip.ProgramStart;

namespace Snip.Fd.Exec;

/// <summary>Turns a command line into what a program is started with, so that the program fd would run is the one that runs. Starts nothing.</summary>
internal static class FdProcessStart
{
    /// <summary>Finds the program and prepares its start, with its output and errors redirected.</summary>
    /// <param name="commandLine">The program and its arguments.</param>
    /// <param name="files">The system to search.</param>
    /// <param name="workingDirectory">
    /// The full path to start the program in, from which a relative path to it starts; <see langword="null"/> for the process's own.
    /// </param>
    /// <returns>What to start, or why fd starts nothing.</returns>
    public static (PreparedStart? Start, FdCommandOutcome? Failure) For(IReadOnlyList<string> commandLine, ProgramFileSystem files, string? workingDirectory = null)
    {
        string program = commandLine[0];
        ProgramFileSystem searched = workingDirectory is null ? files : LookingFrom(workingDirectory, files);
        FdProgramLookup lookup = new FdProgramSearch(searched).Find(program);
        if (lookup.Path is not string found)
        {
            return (null, lookup.Failure);
        }

        (PreparedStart? start, FdCommandOutcome? failure) = files.IsWindows
            ? OnWindows(commandLine, found, files, workingDirectory)
            : (OffWindows(commandLine, found, files, workingDirectory), null);
        return (start?.Redirecting(input: false, output: true, error: true), failure);
    }

    // Windows takes the file and the name apart, so the program is given the name as it came, as Rust does (measured on fd 10.5.2).
    private static (PreparedStart? Start, FdCommandOutcome? Failure) OnWindows(
        IReadOnlyList<string> commandLine, string found, ProgramFileSystem files, string? workingDirectory)
    {
        if (commandLine.Any(text => text.Contains('\0')))
        {
            return (null, FdCommandOutcome.LaunchFailed("nul byte found in provided data"));
        }

        string path = workingDirectory is null ? files.FullPath(found) : FullPathFrom(workingDirectory, found, files);
        IEnumerable<string> arguments = commandLine.Skip(1);
        WindowsSpawnRequest request;
        if (!RustBatchFileCommandLine.IsBatchFile(path))
        {
            request = new WindowsSpawnRequest(path, WindowsSpawnTexts.CommandLineOf(commandLine[0], arguments));
        }
        else if (RustBatchFileCommandLine.ArgumentsFor(path, arguments) is string line)
        {
            request = new WindowsSpawnRequest(files.CommandInterpreter, "cmd.exe " + line);
        }
        else
        {
            return (null, FdCommandOutcome.LaunchFailed("batch file arguments are invalid"));
        }

        return (new PreparedStart(null, request with { WorkingDirectory = workingDirectory }), null);
    }

    // Elsewhere .NET has one text for the file and the name, and looks for a relative path from the process's working directory.
    private static PreparedStart OffWindows(IReadOnlyList<string> commandLine, string found, ProgramFileSystem files, string? workingDirectory)
    {
        string program = commandLine[0];
        if (workingDirectory is not null)
        {
            found = FullPathFrom(workingDirectory, found, files);
            program = files.IsPath(program) ? found : program;
        }

        ProcessStartInfo start = Start(ProgramStartName.For(program, found, files), commandLine.Skip(1));
        start.WorkingDirectory = workingDirectory ?? string.Empty;
        return new PreparedStart(start, null);
    }

    private static ProgramFileSystem LookingFrom(string directory, ProgramFileSystem files) =>
        files with { Look = path => files.Look(FullPathFrom(directory, path, files)) };

    // Not Path.GetFullPath, which on Linux and macOS drops .. after a link. On Windows \tool is on the directory's drive.
    private static string FullPathFrom(string directory, string path, ProgramFileSystem files)
    {
        if (files.IsFullPath(path))
        {
            return path;
        }

        return files.IsWindows && (path.StartsWith('\\') || path.StartsWith('/')) ? directory[..2] + path : files.Join(directory, path);
    }

    // Elsewhere than on Windows a text can stand for bytes that are not UTF-8, which only the shell passes on.
    private static ProcessStartInfo Start(string name, IEnumerable<string> arguments) =>
        ByteKeepingCommandLine.IsNeededFor(arguments.Prepend(name))
            ? new ProcessStartInfo(ByteKeepingCommandLine.Shell, ByteKeepingCommandLine.ShellArgumentsFor(arguments.Prepend(name)))
            : new ProcessStartInfo(name, arguments);
}

using System.Diagnostics;
using Snip.ProgramStart;

namespace Snip.Fd.Exec;

/// <summary>Turns a command line into what <see cref="Process"/> is started with, so that the program fd would run is the one that runs. Starts nothing.</summary>
internal static class FdProcessStart
{
    /// <summary>Finds the program and prepares its start, with its output and errors redirected.</summary>
    /// <param name="commandLine">The program and its arguments.</param>
    /// <param name="files">The system to search.</param>
    /// <param name="workingDirectory">
    /// The full path to start the program in, from which a relative path to it starts; <see langword="null"/> for the process's own.
    /// </param>
    /// <returns>What to start, or why fd starts nothing.</returns>
    public static (ProcessStartInfo? Start, FdCommandOutcome? Failure) For(IReadOnlyList<string> commandLine, ProgramFileSystem files, string? workingDirectory = null)
    {
        string program = commandLine[0];
        ProgramFileSystem searched = workingDirectory is null ? files : LookingFrom(workingDirectory, files);
        FdProgramLookup lookup = new FdProgramSearch(searched).Find(program);
        if (lookup.Path is not string found)
        {
            return (null, lookup.Failure);
        }

        if (workingDirectory is not null)
        {
            (program, found) = InDirectory(workingDirectory, program, found, files);
        }

        (ProcessStartInfo? start, FdCommandOutcome? failure) = StartOf(program, found, commandLine.Skip(1), files);
        if (start is not null)
        {
            start.WorkingDirectory = workingDirectory ?? string.Empty;
        }

        return (start, failure);
    }

    private static (ProcessStartInfo? Start, FdCommandOutcome? Failure) StartOf(string program, string found, IEnumerable<string> arguments, ProgramFileSystem files)
    {
        if (!files.IsWindows || !RustBatchFileCommandLine.IsBatchFile(found))
        {
            return (Redirected(Start(ProgramStartName.For(program, found, files), arguments, files.IsWindows)), null);
        }

        return RustBatchFileCommandLine.ArgumentsFor(files.FullPath(found), arguments) is string line
            ? (Redirected(new ProcessStartInfo(files.CommandInterpreter, line)), null)
            : (null, FdCommandOutcome.LaunchFailed("batch file arguments are invalid"));
    }

    // .NET and Windows look for a relative path from the process's working directory, so both are given the full one.
    private static (string Program, string Found) InDirectory(string directory, string program, string found, ProgramFileSystem files)
    {
        string full = FullPathFrom(directory, found, files);
        return (files.IsPath(program) ? full : program, full);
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

    // Windows' names are text of their own, half a surrogate pair included, so only elsewhere does a text stand for bytes.
    private static ProcessStartInfo Start(string name, IEnumerable<string> arguments, bool isWindows) =>
        !isWindows && ByteKeepingCommandLine.IsNeededFor(arguments.Prepend(name))
            ? new ProcessStartInfo(ByteKeepingCommandLine.Shell, ByteKeepingCommandLine.ShellArgumentsFor(arguments.Prepend(name)))
            : new ProcessStartInfo(name, arguments);

    private static ProcessStartInfo Redirected(ProcessStartInfo start)
    {
        start.UseShellExecute = false;
        start.RedirectStandardOutput = true;
        start.RedirectStandardError = true;
        return start;
    }
}

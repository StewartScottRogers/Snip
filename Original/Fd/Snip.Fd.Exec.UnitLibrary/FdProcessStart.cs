using System.Diagnostics;
using Snip.ProgramStart;

namespace Snip.Fd.Exec;

/// <summary>Turns a command line into what <see cref="Process"/> is started with, so that the program fd would run is the one that runs. Starts nothing.</summary>
internal static class FdProcessStart
{
    /// <summary>Finds the program and prepares its start, with its output and errors redirected.</summary>
    /// <param name="commandLine">The program and its arguments.</param>
    /// <param name="files">The system to search.</param>
    /// <returns>What to start, or why fd starts nothing.</returns>
    public static (ProcessStartInfo? Start, FdCommandOutcome? Failure) For(IReadOnlyList<string> commandLine, ProgramFileSystem files)
    {
        string program = commandLine[0];
        FdProgramLookup lookup = new FdProgramSearch(files).Find(program);
        if (lookup.Path is not string found)
        {
            return (null, lookup.Failure);
        }

        IEnumerable<string> arguments = commandLine.Skip(1);
        if (!files.IsWindows || !RustBatchFileCommandLine.IsBatchFile(found))
        {
            return (Redirected(Start(ProgramStartName.For(program, found, files), arguments, files.IsWindows)), null);
        }

        return RustBatchFileCommandLine.ArgumentsFor(files.FullPath(found), arguments) is string line
            ? (Redirected(new ProcessStartInfo(files.CommandInterpreter, line)), null)
            : (null, FdCommandOutcome.LaunchFailed("batch file arguments are invalid"));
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

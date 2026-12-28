using System.Diagnostics;
using Snip.ProgramStart;

namespace Snip.Bat.Pager;

/// <summary>Turns a pager that <see cref="PagerProgramSearch"/> found into what it is started with, so that no other file runs. Starts nothing.</summary>
internal static class PagerProcessStart
{
    /// <summary>Prepares the start of a pager.</summary>
    /// <param name="programPath">The program's path, which on Windows is also the name the pager sees as its own, as under bat (measured on 0.27.0).</param>
    /// <param name="arguments">Its arguments.</param>
    /// <param name="files">The system it is on.</param>
    /// <returns>What to start, or <see langword="null"/> for a NUL, which would cut the path or an argument short, and for a batch file with an argument that cannot be passed on safely.</returns>
    public static PreparedStart? For(string programPath, IReadOnlyList<string> arguments, ProgramFileSystem files)
    {
        if (arguments.Append(programPath).Any(text => text.Contains('\0')))
        {
            return null;
        }

        // .NET and Windows would look for a relative path in other directories too.
        string path = files.FullPath(programPath);
        return files.IsWindows
            ? OnWindows(programPath, FileRustStarts(path, files), arguments, files)
            : new PreparedStart(new ProcessStartInfo(path, arguments), null);
    }

    private static PreparedStart? OnWindows(string name, string path, IReadOnlyList<string> arguments, ProgramFileSystem files)
    {
        // A name with a quote is no file of Windows'.
        if (name.Contains('"'))
        {
            return null;
        }

        if (!RustBatchFileCommandLine.IsBatchFile(path))
        {
            return new PreparedStart(null, new WindowsSpawnRequest(path, WindowsSpawnTexts.CommandLineOf(name, arguments)));
        }

        return RustBatchFileCommandLine.ArgumentsFor(path, arguments) is string line
            ? new PreparedStart(null, new WindowsSpawnRequest(files.CommandInterpreter, "cmd.exe " + line))
            : null;
    }

    // For a path that does not end in .exe, the file with .exe behind it when there is one.
    private static string FileRustStarts(string path, ProgramFileSystem files)
    {
        string withExe = path + ".exe";
        bool isExe = path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase);
        return !isExe && files.Look(withExe) != ProgramFileKind.Missing ? withExe : path;
    }
}

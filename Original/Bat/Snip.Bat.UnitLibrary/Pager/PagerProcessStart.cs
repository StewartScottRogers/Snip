using System.Diagnostics;
using Snip.ProgramStart;

namespace Snip.Bat.Pager;

/// <summary>Turns a pager that <see cref="PagerProgramSearch"/> found into what <see cref="Process"/> is started with, so that no other file runs. Starts nothing.</summary>
internal static class PagerProcessStart
{
    /// <summary>Prepares the start of a pager.</summary>
    /// <param name="programPath">The program's path; .NET would look for a relative one in other directories too.</param>
    /// <param name="arguments">Its arguments.</param>
    /// <param name="files">The system it is on.</param>
    /// <returns>What to start, or <see langword="null"/> for a NUL, which would cut the path or an argument short, and for a batch file with an argument that cannot be passed on safely.</returns>
    public static ProcessStartInfo? For(string programPath, IReadOnlyList<string> arguments, ProgramFileSystem files)
    {
        if (arguments.Append(programPath).Any(text => text.Contains('\0')))
        {
            return null;
        }

        string path = FileRustStarts(files.FullPath(programPath), files);
        if (!files.IsWindows || !RustBatchFileCommandLine.IsBatchFile(path))
        {
            return new ProcessStartInfo(path, arguments);
        }

        return RustBatchFileCommandLine.ArgumentsFor(path, arguments) is string line ? new ProcessStartInfo(files.CommandInterpreter, line) : null;
    }

    // On Windows, for a path that does not end in .exe, the file with .exe behind it when there is one.
    private static string FileRustStarts(string path, ProgramFileSystem files)
    {
        string withExe = path + ".exe";
        bool isExe = !files.IsWindows || path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase);
        return !isExe && files.Look(withExe) != ProgramFileKind.Missing ? withExe : path;
    }
}

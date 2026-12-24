namespace Snip.ProgramStart;

/// <summary>
/// What to give <c>Process.Start</c> so that it starts the file that was found and no other. A program sees that text as its own name
/// (<c>$0</c>, or in its messages), so it is the name as given when the system finds the same file by it, and else the full path.
/// </summary>
public static class ProgramStartName
{
    /// <summary>Gives the name to start a program by.</summary>
    /// <param name="program">The program as given, a name or a path.</param>
    /// <param name="found">The file it was found to be.</param>
    /// <param name="files">The system it was found on.</param>
    /// <returns><paramref name="program"/>, or the full path of <paramref name="found"/>.</returns>
    public static string For(string program, string found, ProgramFileSystem files)
    {
        ArgumentNullException.ThrowIfNull(program);
        ArgumentNullException.ThrowIfNull(files);
        string path = files.FullPath(found);
        string file = FileLookedFor(program, files);
        bool isFileOfThatName = IsSame(FileNameOf(path, files), FileNameOf(file, files), files) && files.Look(path) != ProgramFileKind.Missing;
        bool isTakenAsGiven = files.IsPath(program) || files.IsFullPath(found);
        return isFileOfThatName && isTakenAsGiven && NothingComesBefore(program, file, path, files) ? program : path;
    }

    // CreateProcess adds .exe to a name without a dot.
    private static string FileLookedFor(string program, ProgramFileSystem files) =>
        files.IsWindows && !FileNameOf(program, files).Contains('.', StringComparison.Ordinal) ? program + ".exe" : program;

    private static bool NothingComesBefore(string program, string file, string path, ProgramFileSystem files) =>
        program == program.Trim()
        && (files.IsFullPath(program) || NothingIsFoundBefore(program, file, path, files));

    private static bool NothingIsFoundBefore(string program, string file, string path, ProgramFileSystem files) =>
        SearchesFullPathsOnly(program, files)
        && DirectoriesBefore(program, files).Select(directory => files.Join(directory, file)).All(other => files.Look(other) == ProgramFileKind.Missing || IsSame(other, path, files));

    // An empty or relative directory in PATH depends on the current one, and only the upstreams know a quoted one.
    private static bool SearchesFullPathsOnly(string program, ProgramFileSystem files) =>
        files.IsPath(program)
        || (files.ReadVariable("PATH") is string searchPath
            && !(files.IsWindows && searchPath.Contains('"', StringComparison.Ordinal))
            && SearchPath.Split(searchPath, files.IsWindows).All(files.IsFullPath));

    // CreateProcess and .NET look for a relative path beside the running program before they take it from the current directory.
    private static IEnumerable<string> DirectoriesBefore(string program, ProgramFileSystem files) =>
        files.IsPath(program) ? [files.ApplicationDirectory]
        : files.IsWindows ? [files.ApplicationDirectory, files.CurrentDirectory(), files.SystemDirectory, files.Join(files.WindowsDirectory, "System"), files.WindowsDirectory]
        : [files.ApplicationDirectory, files.CurrentDirectory()];

    private static string FileNameOf(string path, ProgramFileSystem files) => path[(path.AsSpan().LastIndexOfAny(files.IsWindows ? @":\/" : "/") + 1)..];

    private static bool IsSame(string path, string other, ProgramFileSystem files) =>
        string.Equals(path, other, files.IsWindows ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
}

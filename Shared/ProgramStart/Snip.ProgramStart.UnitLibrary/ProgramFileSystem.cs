using System.Diagnostics.CodeAnalysis;

namespace Snip.ProgramStart;

/// <summary>What finding a program depends on: the system, its variables and directories, and what is at a path.</summary>
/// <param name="IsWindows">Whether to follow Windows.</param>
/// <param name="ReadVariable">Reads an environment variable; <see langword="null"/> when it is not set.</param>
/// <param name="CurrentDirectory">Gives the full path of the current directory.</param>
/// <param name="ApplicationDirectory">The directory of the running program, where the system looks first.</param>
/// <param name="WindowsDirectory">The Windows directory; not used elsewhere.</param>
/// <param name="Look">Tells what is at a path.</param>
public sealed record ProgramFileSystem(
    bool IsWindows,
    Func<string, string?> ReadVariable,
    Func<string> CurrentDirectory,
    string ApplicationDirectory,
    string WindowsDirectory,
    Func<string, ProgramFileKind> Look)
{
    // Where Linux and macOS keep stty and tput.
    private const string UsualUnixPath = "/usr/bin:/bin";

    /// <summary>Gets the real ones of this process.</summary>
    public static ProgramFileSystem OfThisProcess { get; } = ForThisProcess();

    /// <summary>Gets the directory of Windows' own programs.</summary>
    public string SystemDirectory => Join(WindowsDirectory, "System32");

    /// <summary>Gets the path of <c>cmd.exe</c>, whatever <c>PATH</c> and <c>COMSPEC</c> say.</summary>
    public string CommandInterpreter => Join(SystemDirectory, "cmd.exe");

    /// <summary>Whether a program is given with a directory, and so is not looked for in <c>PATH</c>.</summary>
    /// <param name="program">The program as given.</param>
    /// <returns><see langword="true"/> for a path.</returns>
    public bool IsPath(string program) => program.AsSpan().ContainsAny(IsWindows ? @":\/" : "/");

    /// <summary>Whether a path means the same file whatever the current directory is.</summary>
    /// <param name="path">The path.</param>
    /// <returns><see langword="true"/> for a full path.</returns>
    public bool IsFullPath(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        return IsWindows
            ? path.Length > 2 && ((path[1] == ':' && IsSeparator(path[2])) || (IsSeparator(path[0]) && IsSeparator(path[1])))
            : path.StartsWith('/');
    }

    /// <summary>Puts a name behind a directory; an empty directory is the current one.</summary>
    /// <param name="directory">The directory.</param>
    /// <param name="name">The name.</param>
    /// <returns>The path.</returns>
    public string Join(string directory, string name)
    {
        ArgumentNullException.ThrowIfNull(directory);
        string separator = IsWindows ? "\\" : "/";
        return directory.Length == 0 ? $".{separator}{name}"
            : IsSeparator(directory[^1]) ? directory + name
            : directory + separator + name;
    }

    /// <summary>Makes a path full, so that the system looks nowhere else for it.</summary>
    /// <param name="path">A full path, or one that starts at the current directory.</param>
    /// <returns>The full path. One of Windows that starts at a drive (<c>C:tool</c>, <c>\tool</c>) is given back, since the system searches for none either.</returns>
    public string FullPath(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        bool startsAtDrive = IsWindows && (path.Contains(':', StringComparison.Ordinal) || path.StartsWith('\\') || path.StartsWith('/'));
        return startsAtDrive || IsFullPath(path) ? path : Join(CurrentDirectory(), path);
    }

    /// <summary>
    /// Finds a program that snip needs for itself, which nobody asked for by name: only in the directories of <c>PATH</c> given in full, so
    /// that no file of the current directory can be it.
    /// </summary>
    /// <param name="name">The program's file name.</param>
    /// <returns>Its full path, or <see langword="null"/>.</returns>
    public string? FindInFullPathDirectories(string name) =>
        SearchPath.Split(ReadVariable("PATH") ?? UsualUnixPath, IsWindows)
            .Where(IsFullPath)
            .Select(directory => Join(directory, name))
            .FirstOrDefault(path => Look(path) == ProgramFileKind.Executable);

    private bool IsSeparator(char character) => character == '/' || (IsWindows && character == '\\');

    [ExcludeFromCodeCoverage(Justification = "Asks the real operating system, each its own way.")]
    private static ProgramFileSystem ForThisProcess() => new(
        OperatingSystem.IsWindows(),
        Environment.GetEnvironmentVariable,
        Directory.GetCurrentDirectory,
        Path.GetDirectoryName(Environment.ProcessPath) ?? AppContext.BaseDirectory,
        Environment.GetFolderPath(Environment.SpecialFolder.Windows),
        LookAtDisk);

    [ExcludeFromCodeCoverage(Justification = "Asks the real operating system, each its own way.")]
    private static ProgramFileKind LookAtDisk(string path)
    {
        const UnixFileMode AnyExecute = UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute;
        return Directory.Exists(path) ? ProgramFileKind.Directory
            : !File.Exists(path) ? ProgramFileKind.Missing
            : OperatingSystem.IsWindows() || (File.GetUnixFileMode(path) & AnyExecute) != 0 ? ProgramFileKind.Executable
            : ProgramFileKind.NotExecutable;
    }
}

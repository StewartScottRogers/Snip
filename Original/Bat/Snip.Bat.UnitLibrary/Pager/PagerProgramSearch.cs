using Snip.ProgramStart;

namespace Snip.Bat.Pager;

/// <summary>Finds the pager's program on the <c>PATH</c>, never in the working directory: as grep-cli's
/// <c>resolve_binary</c> does for bat on Windows, and as <c>execvp</c> does elsewhere.</summary>
internal static class PagerProgramSearch
{
    // execvp's search path when PATH is not set.
    private const string DefaultUnixPath = "/bin:/usr/bin";

    private static readonly string[] WindowsExtensions = [".com", ".exe"];

    /// <summary>Finds a program.</summary>
    /// <param name="program">The program as given.</param>
    /// <param name="searchPath">The value of <c>PATH</c>, or <see langword="null"/>.</param>
    /// <param name="windows">Whether this is Windows.</param>
    /// <param name="isProgram">Whether a path names a file that can be started.</param>
    /// <returns>The program's path, or <see langword="null"/> when the <c>PATH</c> does not hold it. A path given in full is returned unchecked.</returns>
    public static string? Find(string program, string? searchPath, bool windows, Func<string, bool> isProgram) =>
        windows ? FindOnWindows(program, searchPath, isProgram) : FindElsewhere(program, searchPath, isProgram);

    private static string? FindOnWindows(string program, string? searchPath, Func<string, bool> isProgram)
    {
        if (IsFullWindowsPath(program))
        {
            return program;
        }

        string[] names = Path.HasExtension(program) ? [program] : [program, .. WindowsExtensions.Select(extension => program + extension)];
        return SearchPath.Split(searchPath ?? string.Empty, isWindows: true)
            .Where(folder => folder.Length > 0)
            .Select(folder => folder.TrimEnd('\\'))
            .SelectMany(folder => names.Select(name => folder + '\\' + name))
            .FirstOrDefault(isProgram);
    }

    private static bool IsFullWindowsPath(string program) =>
        program.StartsWith(@"\\", StringComparison.Ordinal) || (program.Length > 2 && program[1] == ':' && program[2] is ('\\' or '/'));

    private static string? FindElsewhere(string program, string? searchPath, Func<string, bool> isProgram)
    {
        if (program.Contains('/'))
        {
            return program;
        }

        return (searchPath ?? DefaultUnixPath)
            .Split(':')
            .Select(folder => folder.Length == 0 ? program : folder.TrimEnd('/') + '/' + program)
            .FirstOrDefault(isProgram);
    }
}

namespace Snip.ProgramStart;

/// <summary>Makes a <see cref="ProgramFileSystem"/> of a few files, for either system on any system.</summary>
internal static class ProgramFiles
{
    /// <summary>A Windows where the program runs from <c>C:\app</c> in <c>C:\here</c>.</summary>
    public static ProgramFileSystem OnWindows(Dictionary<string, string> variables, params string[] files) => new(
        true, variables.GetValueOrDefault, () => @"C:\here", @"C:\app", @"C:\Windows", Looking(files, StringComparer.OrdinalIgnoreCase));

    /// <summary>A Unix where the program runs from <c>/app</c> in <c>/here</c>.</summary>
    public static ProgramFileSystem OnUnix(string? searchPath, params string[] files) => new(
        false, name => name == "PATH" ? searchPath : null, () => "/here", "/app", string.Empty, Looking(files, StringComparer.Ordinal));

    // A file that starts with "dir " or "text " is a directory or a file nobody may execute.
    private static Func<string, ProgramFileKind> Looking(string[] files, StringComparer comparer) => path =>
        files.Contains(path, comparer) ? ProgramFileKind.Executable
        : files.Contains("dir " + path, comparer) ? ProgramFileKind.Directory
        : files.Contains("text " + path, comparer) ? ProgramFileKind.NotExecutable
        : ProgramFileKind.Missing;
}

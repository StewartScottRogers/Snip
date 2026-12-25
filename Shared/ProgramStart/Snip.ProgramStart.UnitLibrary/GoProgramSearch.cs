namespace Snip.ProgramStart;

/// <summary>
/// Finds the program Go's <c>exec.Command</c> starts, as measured with fzf 0.76.0 and gdu 6.0.0. A name is looked for in <c>PATH</c>, on
/// Windows with the extensions of <c>PATHEXT</c>. When what is found first depends on the current directory it is refused, also when a later
/// directory has the program; on Windows the current directory itself comes first, unless <c>NoDefaultCurrentDirectoryInExePath</c> is set.
/// </summary>
/// <param name="files">The system to search.</param>
public sealed class GoProgramSearch(ProgramFileSystem files)
{
    private const string UsualExtensions = ".com;.exe;.bat;.cmd";

    /// <summary>Finds a program.</summary>
    /// <param name="program">Its name or its path.</param>
    /// <returns>
    /// The path, or why there is none. A path as <paramref name="program"/> is not checked, for starting it to fail; on Windows it gets
    /// its extension, and one that has none and is not found is a failure here.
    /// </returns>
    public GoProgramLookup Find(string program)
    {
        ArgumentNullException.ThrowIfNull(program);
        return files.IsPath(program) ? FindPath(program) : FindName(program);
    }

    private GoProgramLookup FindPath(string program) =>
        !files.IsWindows || WithExtension(program) is not null || HasExtension(program)
            ? new GoProgramLookup(files.IsWindows ? WithExtension(program) ?? program : program, null)
            : NotFound(program);

    private GoProgramLookup FindName(string program)
    {
        string? found = Directories().Select(directory => WithExtension(files.Join(directory, program))).FirstOrDefault(path => path is not null);
        return IsHiddenByCurrentDirectory(program, found) || IsRelative(found) ? Failed(program, "cannot run executable found relative to current directory")
            : found is null ? NotFound(program)
            : new GoProgramLookup(found, null);
    }

    private bool IsHiddenByCurrentDirectory(string program, string? found) =>
        LooksInCurrentDirectory()
        && WithExtension(files.Join(files.CurrentDirectory(), program)) is string here
        && !string.Equals(here, found, StringComparison.OrdinalIgnoreCase);

    private bool IsRelative(string? found) => found is not null && !files.IsFullPath(found);

    private bool LooksInCurrentDirectory() => files.IsWindows && files.ReadVariable("NoDefaultCurrentDirectoryInExePath") is null;

    private GoProgramLookup NotFound(string program) =>
        Failed(program, $"executable file not found in {(files.IsWindows ? "%PATH%" : "$PATH")}");

    // Go quotes the program; of what it escapes only these two can be in a name anyone uses.
    private static GoProgramLookup Failed(string program, string reason) =>
        new(null, $"exec: \"{program.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal)}\": {reason}");

    // An empty directory is the current one, except on Windows, where Go skips it. An empty PATH has none.
    private IEnumerable<string> Directories() =>
        files.ReadVariable("PATH") is { Length: > 0 } searchPath
            ? SearchPath.Split(searchPath, files.IsWindows).Where(directory => directory.Length > 0 || !files.IsWindows)
            : [];

    private string? WithExtension(string path) => Candidates(path).FirstOrDefault(candidate => files.Look(candidate) == ProgramFileKind.Executable);

    private IEnumerable<string> Candidates(string path)
    {
        if (!files.IsWindows)
        {
            return [path];
        }

        string listed = files.ReadVariable("PATHEXT") is { Length: > 0 } set ? set : UsualExtensions;
        IEnumerable<string> extended = listed
            .Split(';', StringSplitOptions.RemoveEmptyEntries)
            .Select(extension => path + (extension[0] == '.' ? string.Empty : ".") + extension.ToLowerInvariant());
        return HasExtension(path) ? extended.Prepend(path) : extended;
    }

    private static bool HasExtension(string path) => path.LastIndexOf('.') > path.AsSpan().LastIndexOfAny(@":\/");
}

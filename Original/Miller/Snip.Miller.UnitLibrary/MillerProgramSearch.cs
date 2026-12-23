namespace Snip.Miller;

/// <summary>
/// Finds the program a name without a directory means, as mlr 6.24.0 does with Go's <c>exec.LookPath</c>: in the
/// directories of the run's own <c>PATH</c>, on Windows with the extensions of its <c>PATHEXT</c>. A program that only a
/// relative directory or the current directory gives is refused.
/// </summary>
/// <param name="onWindows">Whether to search as on Windows.</param>
/// <param name="readVariable">Reads one of the run's environment variables.</param>
/// <param name="currentDirectory">Gives the current directory.</param>
/// <param name="isProgram">Whether a path is a file that can be run.</param>
internal sealed class MillerProgramSearch(bool onWindows, Func<string, string?> readVariable, Func<string> currentDirectory, Func<string, bool> isProgram)
{
    private const string DefaultExtensions = ".com;.exe;.bat;.cmd";

    /// <summary>Finds a program.</summary>
    /// <param name="program">The name; one that has a directory is given back as it is.</param>
    /// <returns>The path, or <see langword="null"/> when there is none that may run.</returns>
    public string? Find(string program)
    {
        bool hasDirectory = program.AsSpan().IndexOfAny(onWindows ? @":\/" : "/") >= 0;
        return hasDirectory ? program : this.FindInPath(program);
    }

    /// <summary>
    /// Finds what to start a program by. That is its name when the operating system would find the same file by it, because
    /// the program sees it as its own name (<c>$0</c>), and else its path.
    /// </summary>
    /// <param name="program">The name.</param>
    /// <param name="processPath">The process's own <c>PATH</c>, which the operating system searches.</param>
    /// <param name="directoriesBeforePath">The directories the operating system searches before it.</param>
    /// <returns>The name or path, or <see langword="null"/> when there is no program that may run.</returns>
    public string? FindStartName(string program, string? processPath, IEnumerable<string?> directoriesBeforePath)
    {
        string? found = this.Find(program);
        string file = onWindows && !program.Contains('.', StringComparison.Ordinal) ? program + ".exe" : program;
        bool nameFindsIt = readVariable("PATH") == processPath
            && this.IsSamePath(Path.GetFileName(found), file)
            && directoriesBeforePath.Select(directory => Path.Join(directory, file)).All(path => !isProgram(path) || this.IsSamePath(path, found));
        return nameFindsIt ? program : found;
    }

    private string? FindInPath(string program)
    {
        string? found = this.Directories().Select(directory => this.FindIn(directory, program)).FirstOrDefault(path => path is not null);
        return found is not null && Path.IsPathFullyQualified(found) && !this.IsHiddenByCurrentDirectory(program, found) ? found : null;
    }

    private bool IsSamePath(string? path, string? other) =>
        string.Equals(path, other, onWindows ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);

    /// <summary>On Windows the current directory comes first, and Go refuses a program from there, unless <c>PATH</c> gives the same file.</summary>
    private bool IsHiddenByCurrentDirectory(string program, string found) =>
        onWindows
        && readVariable("NoDefaultCurrentDirectoryInExePath") is null
        && this.FindIn(currentDirectory(), program) is string here
        && !string.Equals(Path.GetFullPath(here), Path.GetFullPath(found), StringComparison.OrdinalIgnoreCase);

    private string? FindIn(string directory, string program)
    {
        string path = Path.Join(directory, program);
        return this.Extensions(program).Select(extension => path + extension).FirstOrDefault(isProgram);
    }

    /// <summary>What may follow the name: nothing outside Windows; there <c>PATHEXT</c>'s extensions, after nothing when the name has one.</summary>
    private IEnumerable<string> Extensions(string program)
    {
        if (!onWindows)
        {
            return [string.Empty];
        }

        string? listed = readVariable("PATHEXT");
        IEnumerable<string> extensions = (string.IsNullOrEmpty(listed) ? DefaultExtensions : listed)
            .Split(';', StringSplitOptions.RemoveEmptyEntries)
            .Select(extension => extension.StartsWith('.') ? extension : "." + extension);
        return program.Contains('.', StringComparison.Ordinal) ? extensions.Prepend(string.Empty) : extensions;
    }

    /// <summary>The directories of <c>PATH</c>: an empty one is the current directory outside Windows and left out there, where quotes may enclose a <c>;</c>.</summary>
    private IEnumerable<string> Directories()
    {
        string path = readVariable("PATH") ?? string.Empty;
        if (!onWindows)
        {
            return path.Length == 0 ? [] : path.Split(':').Select(directory => directory.Length == 0 ? "." : directory);
        }

        // Every second part between quotes was inside them, so its semicolons separate nothing.
        IEnumerable<string> parts = path.Split('"').Select((part, index) => index % 2 == 0 ? part.Replace(';', '\0') : part);
        return string.Concat(parts).Split('\0', StringSplitOptions.RemoveEmptyEntries);
    }
}

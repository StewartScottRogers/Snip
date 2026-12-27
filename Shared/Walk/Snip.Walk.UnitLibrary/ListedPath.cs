namespace Snip.Walk;

/// <summary>
/// Writes the full path of a walked entry so that Windows opens the entry its folder lists, not a neighbour (ADR-0397).
/// Windows drops dots and spaces from the end of a name it is given, so <c>a.</c> opens <c>a</c>; behind <c>\\?\</c> it changes
/// nothing. Elsewhere every path is returned as it is.
/// </summary>
/// <remarks>
/// A folder is opened as <c>name\*</c>, which is how Rust's <c>read_dir</c>, and so fd and ripgrep, list one: Windows then keeps a
/// space at the end of the folder's name and drops a dot. A search root's own file is opened by its plain path, as they do.
/// </remarks>
public static class ListedPath
{
    private const string ExactPrefix = @"\\?\";
    private const string DevicePrefix = @"\\.\";
    private const string NetworkPrefix = @"\\";

    /// <summary>Returns the path that opens the entry under exactly the name its folder lists.</summary>
    /// <param name="path">The full path of an entry listed in a folder, as <see cref="WalkEntry.FullPath"/> gives it.</param>
    /// <returns>The path to open; never one to print.</returns>
    public static string OfEntry(string path) => OfEntry(path, OperatingSystem.IsWindows());

    /// <summary>Returns the path that lists the folder as fd and ripgrep list it.</summary>
    /// <param name="path">The folder's full path.</param>
    /// <returns>The path to list; never one to print.</returns>
    public static string OfFolder(string path) => OfFolder(path, OperatingSystem.IsWindows());

    /// <summary>
    /// Returns the path that opens the file Windows finds for a path given to it, written so that what a link there leads to is
    /// written exactly too.
    /// </summary>
    /// <param name="path">A full path.</param>
    /// <returns>The path to open; never one to print.</returns>
    public static string OfPlainPath(string path) => OfPlainPath(path, OperatingSystem.IsWindows());

    /// <summary>
    /// The search root as <c>IgnoreDirectory.OpenRoot</c> must be given it: ending in a separator when it ends in a dot or a space, so
    /// that Windows reads the ignore files of the folder it lists and not those of <c>e</c> for <c>e␠</c>.
    /// </summary>
    /// <param name="root">The root as it was given.</param>
    /// <returns>The root, with a separator added when it needs one.</returns>
    public static string OfIgnoreRoot(string root)
    {
        ArgumentNullException.ThrowIfNull(root);
        return root.EndsWith(' ') || root.EndsWith('.') ? root + Path.DirectorySeparatorChar : root;
    }

    /// <inheritdoc cref="OfEntry(string)"/>
    /// <param name="path">The entry's full path.</param>
    /// <param name="isWindows">Whether the path is one of Windows.</param>
    internal static string OfEntry(string path, bool isWindows)
    {
        if (!isWindows || IsExact(path))
        {
            return path;
        }

        int name = path.LastIndexOf('\\') + 1;
        return OfFolder(path[..name], isWindows) + path[name..];
    }

    /// <inheritdoc cref="OfFolder(string)"/>
    /// <param name="path">The folder's full path.</param>
    /// <param name="isWindows">Whether the path is one of Windows.</param>
    internal static string OfFolder(string path, bool isWindows) =>
        !isWindows || IsExact(path) ? path : WithExactPrefix(Path.GetFullPath(Path.Join(path, "*"))[..^1]);

    /// <inheritdoc cref="OfPlainPath(string)"/>
    /// <param name="path">A full path.</param>
    /// <param name="isWindows">Whether the path is one of Windows.</param>
    internal static string OfPlainPath(string path, bool isWindows) => isWindows ? WithExactPrefix(Path.GetFullPath(path)) : path;

    /// <summary>
    /// The full path of a search root. On Windows it keeps what listing the root needs from the end of its name, which
    /// <see cref="Path.GetFullPath(string, string)"/> drops: <c>e␠</c> is another folder than <c>e</c>.
    /// </summary>
    /// <param name="path">The root as it was given.</param>
    /// <param name="workingDirectory">The full path a relative root starts from.</param>
    /// <param name="isWindows">Whether the path is one of Windows.</param>
    internal static string OfRoot(string path, string workingDirectory, bool isWindows) =>
        isWindows && (path.EndsWith(' ') || path.EndsWith('.'))
            ? Path.TrimEndingDirectorySeparator(FromWorkingDirectory(Path.Join(path, "*"), workingDirectory)[..^1])
            : FromWorkingDirectory(path, workingDirectory);

    /// <summary>
    /// The full path of a path the user gave. A path relative to another drive than the working directory's, such as <c>Z:a</c>, starts
    /// from that drive's current folder, where Windows starts it; <see cref="Path.GetFullPath(string, string)"/> would start at the drive's root.
    /// </summary>
    /// <param name="path">The path as it was given.</param>
    /// <param name="workingDirectory">The full path a relative path starts from.</param>
    /// <returns>The full path.</returns>
    public static string FromWorkingDirectory(string path, string workingDirectory)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(workingDirectory);
        return IsRelativeToADrive(path) && !workingDirectory.StartsWith(path[..2], StringComparison.OrdinalIgnoreCase)
            ? Path.GetFullPath(path)
            : Path.GetFullPath(path, workingDirectory);
    }

    /// <summary>Whether the path starts from the current folder of a drive it names, as <c>Z:</c> and <c>Z:a</c> do; only on Windows.</summary>
    /// <param name="path">The path as it was given.</param>
    internal static bool IsRelativeToADrive(string path) => Path.GetPathRoot(path) is [_, ':'];

    /// <summary>Puts <c>\\?\</c> before a full Windows path that Windows has nothing left to change in.</summary>
    /// <param name="path">The full path.</param>
    internal static string WithExactPrefix(string path)
    {
        if (IsExact(path))
        {
            return path;
        }

        if (path.StartsWith(DevicePrefix, StringComparison.Ordinal))
        {
            return ExactPrefix + path[DevicePrefix.Length..];
        }

        return path.StartsWith(NetworkPrefix, StringComparison.Ordinal) ? string.Concat(ExactPrefix, @"UNC\", path.AsSpan(NetworkPrefix.Length)) : ExactPrefix + path;
    }

    private static bool IsExact(string path) => path.StartsWith(ExactPrefix, StringComparison.Ordinal);
}

namespace Snip.Eza.Tree;

/// <summary>The path of an entry below a directory, as eza 0.23.5 writes it (measured).</summary>
public static class EzaChildPath
{
    /// <summary>
    /// Joins a directory's path and a name in it. Below a drive alone on Windows no separator comes between them: <c>C:src</c> is
    /// <c>src</c> in the drive's working directory, where <c>C:\src</c> is another directory, at its root.
    /// </summary>
    /// <param name="directoryPath">The directory's path.</param>
    /// <param name="name">The entry's name, or <c>..</c>.</param>
    /// <returns>The entry's path.</returns>
    public static string Join(string directoryPath, string name) => Join(directoryPath, name, OperatingSystem.IsWindows());

    /// <summary>Joins a directory's path and a name in it as one platform does.</summary>
    /// <param name="directoryPath">The directory's path.</param>
    /// <param name="name">The entry's name, or <c>..</c>.</param>
    /// <param name="windows">Whether the path is a Windows path.</param>
    /// <returns>The entry's path.</returns>
    internal static string Join(string directoryPath, string name, bool windows) =>
        windows && directoryPath is [_, ':'] ? directoryPath + name : Path.Join(directoryPath, name);
}

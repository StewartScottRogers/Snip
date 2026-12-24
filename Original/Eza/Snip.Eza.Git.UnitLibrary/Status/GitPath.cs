namespace Snip.Eza.Git.Status;

/// <summary>Takes apart and joins paths as git writes them: relative to the top, with '/' separators, the top itself empty.</summary>
internal static class GitPath
{
    /// <summary>Splits a path into its directory and its last name.</summary>
    /// <param name="path">A path that is not the top.</param>
    /// <returns>The directory, empty for the top, and the name.</returns>
    public static (string Directory, string Name) Split(string path)
    {
        int slash = path.LastIndexOf('/');
        return slash < 0 ? (string.Empty, path) : (path[..slash], path[(slash + 1)..]);
    }

    /// <summary>Joins a directory and a name in it.</summary>
    /// <param name="directory">The directory, empty for the top.</param>
    /// <param name="name">The name.</param>
    /// <returns>The path.</returns>
    public static string Join(string directory, string name) => directory.Length == 0 ? name : directory + "/" + name;
}

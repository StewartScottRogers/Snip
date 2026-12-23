namespace Snip.Gdu.Scanner.Unix;

/// <summary>Finds the working directory on Linux and macOS as Go's <c>os.Getwd</c> does, which gdu makes a relative path absolute with.</summary>
internal static class UnixWorkingDirectory
{
    /// <summary>Gives the working directory by the name <c>PWD</c> has for it, so that a link it was entered through stays in the path, or by the system's own name.</summary>
    /// <param name="fileSystem">The file system that tells whether <c>PWD</c> is the working directory.</param>
    /// <param name="pwd">The environment variable <c>PWD</c>, or <see langword="null"/>.</param>
    /// <param name="askTheSystem">Asks the system for the working directory's path.</param>
    /// <returns>The absolute path, as <c>PWD</c> spells it when that is the one.</returns>
    /// <exception cref="AbsolutePathException">The working directory was deleted or may not be searched.</exception>
    public static string Find(IScanFileSystem fileSystem, string? pwd, Func<string> askTheSystem)
    {
        if (pwd is ['/', ..] && IsWorkingDirectory(pwd, fileSystem))
        {
            return pwd;
        }

        try
        {
            return askTheSystem();
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            throw new AbsolutePathException("getwd: " + GoErrorText.DirectoryReadFailure(failure, isFile: false, windows: false), failure);
        }
    }

    private static bool IsWorkingDirectory(string path, IScanFileSystem fileSystem)
    {
        // The working directory is always there to its process, so what is refused is the right to search it.
        ScanEntry here = fileSystem.GetEntry(".")
            ?? throw new AbsolutePathException(GoErrorText.StatFailure(".", "permission denied", windows: false));
        ScanEntry? named = ScanRoots.FollowedEntry(path, fileSystem);
        return named is not null && (named.Device, named.Inode) == (here.Device, here.Inode);
    }
}

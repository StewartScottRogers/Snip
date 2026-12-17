namespace Snip.Fd.Exec;

/// <summary>
/// How paths are written on one platform: the characters that separate components, the one
/// fd uses to join a parent and a file name, and whether <c>C:</c> drive prefixes exist.
/// </summary>
/// <param name="Separators">Every character that separates path components.</param>
/// <param name="JoinSeparator">The separator written when a parent and a name are joined.</param>
/// <param name="HasDriveLetters">Whether a path can begin with a drive letter and colon, as on Windows.</param>
public sealed record FdPathSyntax(string Separators, char JoinSeparator, bool HasDriveLetters)
{
    /// <summary>Paths as Linux and macOS write them: <c>/</c> only, no drives.</summary>
    public static FdPathSyntax Unix { get; } = new("/", '/', false);

    /// <summary>Paths as Windows writes them: <c>\</c> or <c>/</c>, joined with <c>\</c>, with drives.</summary>
    public static FdPathSyntax Windows { get; } = new("\\/", '\\', true);

    /// <summary>The syntax of the platform this process runs on.</summary>
    public static FdPathSyntax Current { get; } = new(
        string.Concat(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
        Path.DirectorySeparatorChar,
        Path.VolumeSeparatorChar != Path.DirectorySeparatorChar);

    /// <summary>Whether <paramref name="character"/> separates path components.</summary>
    /// <param name="character">The character to test.</param>
    /// <returns><see langword="true"/> for a separator.</returns>
    public bool IsSeparator(char character) => Separators.Contains(character, StringComparison.Ordinal);
}
